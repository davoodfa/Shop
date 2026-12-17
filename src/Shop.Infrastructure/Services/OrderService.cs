using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Shop.Application.Common;
using Shop.Application.Modules.Inventory;
using Shop.Application.Modules.Notifications;
using Shop.Application.Modules.Orders;
using Shop.Domain.Modules.Inventory;
using Shop.Domain.Modules.Orders;
using Shop.Domain.Modules.Payments;
using Shop.Domain.Modules.Shipping;
using Shop.Infrastructure.Persistence;

namespace Shop.Infrastructure.Services;

public class OrderService : IOrderService
{
    private readonly ShopDbContext _context;
    private readonly IInventoryService _inventoryService;
    private readonly ICurrentUserService _currentUserService;
    private readonly INotificationService _notificationService;
    private readonly ILogger<OrderService> _logger;

    public OrderService(
        ShopDbContext context,
        IInventoryService inventoryService,
        ICurrentUserService currentUserService,
        INotificationService notificationService,
        ILogger<OrderService> logger)
    {
        _context = context;
        _inventoryService = inventoryService;
        _currentUserService = currentUserService;
        _notificationService = notificationService;
        _logger = logger;
    }

    public async Task<Result<PagedList<OrderSummaryDto>>> GetOrdersAsync(OrderQueryFilter filter, CancellationToken cancellationToken = default)
    {
        var query = _context.Orders.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var search = filter.Search.Trim().ToLower();
            query = query.Where(o => o.OrderNumber.ToLower().Contains(search) || o.CustomerEmail.ToLower().Contains(search));
        }

        if (filter.Status.HasValue)
        {
            query = query.Where(o => o.Status == filter.Status.Value);
        }

        if (filter.FromDateUtc.HasValue)
        {
            query = query.Where(o => o.CreatedAtUtc >= filter.FromDateUtc.Value);
        }

        if (filter.ToDateUtc.HasValue)
        {
            query = query.Where(o => o.CreatedAtUtc <= filter.ToDateUtc.Value);
        }

        query = query.OrderByDescending(o => o.CreatedAtUtc);

        var totalCount = await query.CountAsync(cancellationToken);
        var pageNumber = Math.Max(1, filter.PageNumber);
        var pageSize = Math.Clamp(filter.PageSize, 1, 100);

        var items = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(o => new OrderSummaryDto(
                o.Id,
                o.OrderNumber,
                o.CustomerEmail,
                o.Status,
                o.TotalAmount,
                o.Currency,
                o.Items.Sum(i => i.Quantity),
                o.CreatedAtUtc))
            .ToListAsync(cancellationToken);

        return Result<PagedList<OrderSummaryDto>>.Success(new PagedList<OrderSummaryDto>(items, totalCount, pageNumber, pageSize));
    }

    public async Task<Result<PagedList<OrderSummaryDto>>> GetCustomerOrdersAsync(Guid customerId, int pageNumber = 1, int pageSize = 20, CancellationToken cancellationToken = default)
    {
        var query = _context.Orders
            .AsNoTracking()
            .Where(o => o.CustomerId == customerId)
            .OrderByDescending(o => o.CreatedAtUtc);

        var totalCount = await query.CountAsync(cancellationToken);
        pageNumber = Math.Max(1, pageNumber);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var items = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(o => new OrderSummaryDto(
                o.Id,
                o.OrderNumber,
                o.CustomerEmail,
                o.Status,
                o.TotalAmount,
                o.Currency,
                o.Items.Sum(i => i.Quantity),
                o.CreatedAtUtc))
            .ToListAsync(cancellationToken);

        return Result<PagedList<OrderSummaryDto>>.Success(new PagedList<OrderSummaryDto>(items, totalCount, pageNumber, pageSize));
    }

    public async Task<Result<OrderDetailDto>> GetOrderByIdAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        var order = await _context.Orders
            .AsNoTracking()
            .Include(o => o.Items)
            .Include(o => o.StatusHistory)
            .Include(o => o.OrderNotes)
            .FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken);

        if (order is null)
        {
            return Error.NotFound("Order.NotFound", $"Order with id '{orderId}' was not found.");
        }

        var shipment = await _context.Shipments
            .AsNoTracking()
            .Where(s => s.OrderId == orderId)
            .OrderByDescending(s => s.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

        var paymentStatus = await GetLatestPaymentStatusAsync(orderId, cancellationToken);

        return Result<OrderDetailDto>.Success(MapToDetailDto(order, shipment, paymentStatus));
    }

    public async Task<Result<OrderDetailDto>> GetOrderByNumberAsync(string orderNumber, CancellationToken cancellationToken = default)
    {
        var normalized = orderNumber.Trim().ToUpperInvariant();
        var order = await _context.Orders
            .AsNoTracking()
            .Include(o => o.Items)
            .Include(o => o.StatusHistory)
            .Include(o => o.OrderNotes)
            .FirstOrDefaultAsync(o => o.OrderNumber == normalized, cancellationToken);

        if (order is null)
        {
            return Error.NotFound("Order.NotFound", $"Order '{orderNumber}' was not found.");
        }

        var shipment = await _context.Shipments
            .AsNoTracking()
            .Where(s => s.OrderId == order.Id)
            .OrderByDescending(s => s.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

        var paymentStatus = await GetLatestPaymentStatusAsync(order.Id, cancellationToken);

        return Result<OrderDetailDto>.Success(MapToDetailDto(order, shipment, paymentStatus));
    }

    public async Task<Result> CancelOrderAsync(Guid orderId, CancelOrderRequestDto request, CancellationToken cancellationToken = default)
    {
        var order = await _context.Orders
            .Include(o => o.Items)
            .Include(o => o.StatusHistory)
            .FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken);

        if (order is null)
        {
            return Error.NotFound("Order.NotFound", $"Order with id '{orderId}' was not found.");
        }

        var prevStatus = order.Status;
        if (prevStatus == OrderStatus.Delivered || prevStatus == OrderStatus.Shipped)
        {
            return Error.Validation("Order.CannotCancel", $"Cannot cancel order in status '{prevStatus}'.");
        }

        if (prevStatus == OrderStatus.Cancelled)
        {
            return Error.Validation("Order.AlreadyCancelled", "Order is already cancelled.");
        }

        var currentUserId = _currentUserService.UserId?.ToString();
        var refundRequired = prevStatus == OrderStatus.Paid || prevStatus == OrderStatus.Processing;
        order.Cancel(request.Reason, currentUserId, refundRequired);

        // Sync with Inventory: Release any active stock reservations for this order
        var orderRefId = order.Id.ToString();
        var reservations = await _context.StockReservations
            .Where(r => r.ReferenceType == "Order" && r.ReferenceId == orderRefId && r.Status == StockReservationStatus.Active)
            .ToListAsync(cancellationToken);

        foreach (var res in reservations)
        {
            await _inventoryService.ReleaseReservationAsync(res.Id, cancellationToken);
        }

        // Restock committed inventory if order was already paid or in processing
        if (prevStatus == OrderStatus.Paid || prevStatus == OrderStatus.Processing)
        {
            foreach (var item in order.Items)
            {
                await _inventoryService.ReceiveStockAsync(
                    item.ProductVariantId,
                    warehouseId: null,
                    new StockReceiveRequestDto(item.Quantity, $"Restocked from cancelled order {order.OrderNumber}"),
                    cancellationToken);
            }
        }

        await _context.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result> UpdateOrderStatusAsync(Guid orderId, OrderStatus newStatus, string? comment = null, CancellationToken cancellationToken = default)
    {
        var order = await _context.Orders
            .Include(o => o.Items)
            .Include(o => o.StatusHistory)
            .FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken);

        if (order is null)
        {
            return Error.NotFound("Order.NotFound", $"Order with id '{orderId}' was not found.");
        }

        if (!order.CanTransitionTo(newStatus))
        {
            return Error.Validation("Order.InvalidStatusTransition", $"Cannot transition order from '{order.Status}' to '{newStatus}'.");
        }

        var prevStatus = order.Status;
        var currentUserId = _currentUserService.UserId?.ToString();
        order.ChangeStatus(newStatus, comment, currentUserId);

        // Synchronize inventory reservations:
        var orderRefId = order.Id.ToString();
        if (newStatus == OrderStatus.Paid || newStatus == OrderStatus.Processing)
        {
            // Commit reservations to permanent deductions
            var reservations = await _context.StockReservations
                .Where(r => r.ReferenceType == "Order" && r.ReferenceId == orderRefId && r.Status == StockReservationStatus.Active)
                .ToListAsync(cancellationToken);

            foreach (var res in reservations)
            {
                await _inventoryService.CommitReservationAsync(res.Id, cancellationToken);
            }
        }
        else if (newStatus == OrderStatus.Cancelled)
        {
            // Release reservations
            var reservations = await _context.StockReservations
                .Where(r => r.ReferenceType == "Order" && r.ReferenceId == orderRefId && r.Status == StockReservationStatus.Active)
                .ToListAsync(cancellationToken);

            foreach (var res in reservations)
            {
                await _inventoryService.ReleaseReservationAsync(res.Id, cancellationToken);
            }

            // Restock if committed
            if (prevStatus == OrderStatus.Paid || prevStatus == OrderStatus.Processing)
            {
                foreach (var item in order.Items)
                {
                    await _inventoryService.ReceiveStockAsync(
                        item.ProductVariantId,
                        warehouseId: null,
                        new StockReceiveRequestDto(item.Quantity, $"Restocked from cancelled order {order.OrderNumber}"),
                        cancellationToken);
                }
            }
        }

        await _context.SaveChangesAsync(cancellationToken);

        // Dispatch status transition notification events in background
        try
        {
            var phone = order.CustomerPhone ?? order.ShippingAddress?.PhoneNumber;
            if (!string.IsNullOrWhiteSpace(phone))
            {
                if (newStatus == OrderStatus.Processing)
                {
                    var tokens = new Dictionary<string, string>
                    {
                        ["OrderNumber"] = order.OrderNumber,
                        ["CustomerName"] = order.ShippingAddress?.FullName ?? "مشتری گرامی"
                    };

                    await _notificationService.EnqueueNotificationAsync(
                        notificationType: "OrderPreparing",
                        recipient: phone,
                        channel: Domain.Modules.Notifications.NotificationChannel.Sms,
                        tokens: tokens,
                        language: "fa",
                        orderId: order.Id,
                        idempotencyKey: $"OrderPreparing_{order.Id}_{newStatus}",
                        cancellationToken: cancellationToken);
                }
                else if (newStatus == OrderStatus.Shipped)
                {
                    var shipment = await _context.Shipments
                        .AsNoTracking()
                        .Where(s => s.OrderId == order.Id)
                        .OrderByDescending(s => s.CreatedAtUtc)
                        .FirstOrDefaultAsync(cancellationToken);

                    var tokens = new Dictionary<string, string>
                    {
                        ["OrderNumber"] = order.OrderNumber,
                        ["CustomerName"] = order.ShippingAddress?.FullName ?? "مشتری گرامی",
                        ["TrackingCode"] = shipment?.TrackingNumber ?? "در دست صدور"
                    };

                    await _notificationService.EnqueueNotificationAsync(
                        notificationType: "OrderShipped",
                        recipient: phone,
                        channel: Domain.Modules.Notifications.NotificationChannel.Sms,
                        tokens: tokens,
                        language: "fa",
                        orderId: order.Id,
                        idempotencyKey: $"OrderShipped_{order.Id}_{newStatus}",
                        cancellationToken: cancellationToken);
                }
                else if (newStatus == OrderStatus.Delivered)
                {
                    var tokens = new Dictionary<string, string>
                    {
                        ["OrderNumber"] = order.OrderNumber,
                        ["CustomerName"] = order.ShippingAddress?.FullName ?? "مشتری گرامی"
                    };

                    await _notificationService.EnqueueNotificationAsync(
                        notificationType: "OrderDelivered",
                        recipient: phone,
                        channel: Domain.Modules.Notifications.NotificationChannel.Sms,
                        tokens: tokens,
                        language: "fa",
                        orderId: order.Id,
                        idempotencyKey: $"OrderDelivered_{order.Id}_{newStatus}",
                        cancellationToken: cancellationToken);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to enqueue order status notification for order {OrderNumber} in status {Status}.", order.OrderNumber, newStatus);
        }

        return Result.Success();
    }

    public async Task<Result<OrderNoteDto>> AddOrderNoteAsync(Guid orderId, AddOrderNoteRequestDto request, CancellationToken cancellationToken = default)
    {
        var order = await _context.Orders
            .Include(o => o.OrderNotes)
            .FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken);

        if (order is null)
        {
            return Error.NotFound("Order.NotFound", $"Order with id '{orderId}' was not found.");
        }

        var currentUserId = _currentUserService.UserId?.ToString();
        var note = order.AddNote(request.Note, request.IsCustomerVisible, currentUserId);

        await _context.SaveChangesAsync(cancellationToken);

        return new OrderNoteDto(
            Id: note.Id,
            OrderId: note.OrderId,
            Note: note.Note,
            IsCustomerVisible: note.IsCustomerVisible,
            CreatedAtUtc: note.CreatedAtUtc,
            CreatedBy: note.CreatedBy);
    }

    public async Task<Result<IReadOnlyList<OrderNoteDto>>> GetOrderNotesAsync(Guid orderId, bool includeInternal = false, CancellationToken cancellationToken = default)
    {
        var order = await _context.Orders
            .AsNoTracking()
            .Include(o => o.OrderNotes)
            .FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken);

        if (order is null)
        {
            return Error.NotFound("Order.NotFound", $"Order with id '{orderId}' was not found.");
        }

        var notes = order.OrderNotes
            .Where(n => includeInternal || n.IsCustomerVisible)
            .OrderByDescending(n => n.CreatedAtUtc)
            .Select(n => new OrderNoteDto(
                n.Id,
                n.OrderId,
                n.Note,
                n.IsCustomerVisible,
                n.CreatedAtUtc,
                n.CreatedBy))
            .ToList();

        return Result.Success<IReadOnlyList<OrderNoteDto>>(notes);
    }

    private async Task<PaymentStatus?> GetLatestPaymentStatusAsync(Guid orderId, CancellationToken cancellationToken)
    {
        return await _context.Payments
            .AsNoTracking()
            .Where(p => p.OrderId == orderId)
            .OrderByDescending(p => p.CreatedAtUtc)
            .Select(p => (PaymentStatus?)p.Status)
            .FirstOrDefaultAsync(cancellationToken);
    }

    private static OrderDetailDto MapToDetailDto(Order order, Shipment? shipment = null, PaymentStatus? paymentStatus = null)
    {
        return new OrderDetailDto(
            Id: order.Id,
            OrderNumber: order.OrderNumber,
            CustomerId: order.CustomerId,
            CustomerEmail: order.CustomerEmail,
            CustomerPhone: order.CustomerPhone,
            Status: order.Status,
            ShippingAddress: new AddressDto(
                order.ShippingAddress.FullName,
                order.ShippingAddress.StreetLine1,
                order.ShippingAddress.City,
                order.ShippingAddress.PostalCode,
                order.ShippingAddress.Country,
                order.ShippingAddress.PhoneNumber,
                order.ShippingAddress.StreetLine2,
                order.ShippingAddress.StateOrProvince),
            BillingAddress: order.BillingAddress is not null ? new AddressDto(
                order.BillingAddress.FullName,
                order.BillingAddress.StreetLine1,
                order.BillingAddress.City,
                order.BillingAddress.PostalCode,
                order.BillingAddress.Country,
                order.BillingAddress.PhoneNumber,
                order.BillingAddress.StreetLine2,
                order.BillingAddress.StateOrProvince) : null,
            ShippingMethodName: order.ShippingMethodName,
            ShippingFee: order.ShippingFee,
            Subtotal: order.Subtotal,
            DiscountAmount: order.DiscountAmount,
            CouponCode: order.CouponCode,
            TaxAmount: order.TaxAmount,
            TotalAmount: order.TotalAmount,
            Currency: order.Currency,
            Notes: order.Notes,
            CreatedAtUtc: order.CreatedAtUtc,
            Items: order.Items.Select(i => new OrderItemDto(
                i.Id,
                i.ProductVariantId,
                i.ProductId,
                i.ProductName,
                i.VariantSku,
                i.UnitPrice,
                i.DiscountAmount,
                i.Quantity,
                i.TotalPrice)).ToList(),
            StatusHistory: order.StatusHistory.OrderBy(h => h.CreatedAtUtc).Select(h => new OrderStatusHistoryDto(
                h.Id,
                h.PreviousStatus,
                h.NewStatus,
                h.Comment,
                h.CreatedAtUtc,
                h.CreatedBy)).ToList(),
            Cancellation: order.Cancellation != null ? new OrderCancellationDto(
                order.Cancellation.Reason,
                order.Cancellation.CancelledAtUtc,
                order.Cancellation.CancelledBy,
                order.Cancellation.RefundRequired) : null,
            OrderNotes: order.OrderNotes.OrderByDescending(n => n.CreatedAtUtc).Select(n => new OrderNoteDto(
                n.Id,
                n.OrderId,
                n.Note,
                n.IsCustomerVisible,
                n.CreatedAtUtc,
                n.CreatedBy)).ToList(),
            ShippingCarrier: shipment?.Carrier,
            TrackingNumber: shipment?.TrackingNumber,
            TrackingUrl: shipment?.TrackingUrl,
            PaymentStatus: paymentStatus);
    }
}

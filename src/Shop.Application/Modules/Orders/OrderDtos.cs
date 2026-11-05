using Shop.Application.Common;
using Shop.Domain.Modules.Orders;

namespace Shop.Application.Modules.Orders;

public record AddressDto(
    string FullName,
    string StreetLine1,
    string City,
    string PostalCode,
    string Country,
    string PhoneNumber,
    string? StreetLine2 = null,
    string? StateOrProvince = null);

public record OrderSummaryDto(
    Guid Id,
    string OrderNumber,
    string CustomerEmail,
    OrderStatus Status,
    decimal TotalAmount,
    string Currency,
    int TotalItems,
    DateTime CreatedAtUtc);

public record OrderDetailDto(
    Guid Id,
    string OrderNumber,
    Guid? CustomerId,
    string CustomerEmail,
    string? CustomerPhone,
    OrderStatus Status,
    AddressDto ShippingAddress,
    AddressDto? BillingAddress,
    string ShippingMethodName,
    decimal ShippingFee,
    decimal Subtotal,
    decimal DiscountAmount,
    string? CouponCode,
    decimal TaxAmount,
    decimal TotalAmount,
    string Currency,
    string? Notes,
    DateTime CreatedAtUtc,
    IReadOnlyList<OrderItemDto> Items,
    IReadOnlyList<OrderStatusHistoryDto> StatusHistory,
    OrderCancellationDto? Cancellation = null,
    IReadOnlyList<OrderNoteDto>? OrderNotes = null);

public record OrderCancellationDto(
    string Reason,
    DateTime CancelledAtUtc,
    string? CancelledBy,
    bool RefundRequired);

public record OrderNoteDto(
    Guid Id,
    Guid OrderId,
    string Note,
    bool IsCustomerVisible,
    DateTime CreatedAtUtc,
    string? CreatedBy);

public record AddOrderNoteRequestDto(
    string Note,
    bool IsCustomerVisible = true);

public record OrderItemDto(
    Guid Id,
    Guid ProductVariantId,
    Guid ProductId,
    string ProductName,
    string VariantSku,
    decimal UnitPrice,
    decimal DiscountAmount,
    int Quantity,
    decimal TotalPrice);

public record OrderStatusHistoryDto(
    Guid Id,
    OrderStatus? PreviousStatus,
    OrderStatus NewStatus,
    string? Comment,
    DateTime CreatedAtUtc,
    string? CreatedBy);

public record OrderQueryFilter(
    string? Search = null,
    OrderStatus? Status = null,
    DateTime? FromDateUtc = null,
    DateTime? ToDateUtc = null,
    int PageNumber = 1,
    int PageSize = 20);

public record CancelOrderRequestDto(string Reason);
public record UpdateOrderStatusRequestDto(OrderStatus Status, string? Comment = null);

public interface IOrderService
{
    Task<Result<PagedList<OrderSummaryDto>>> GetOrdersAsync(OrderQueryFilter filter, CancellationToken cancellationToken = default);
    Task<Result<PagedList<OrderSummaryDto>>> GetCustomerOrdersAsync(Guid customerId, int pageNumber = 1, int pageSize = 20, CancellationToken cancellationToken = default);
    Task<Result<OrderDetailDto>> GetOrderByIdAsync(Guid orderId, CancellationToken cancellationToken = default);
    Task<Result<OrderDetailDto>> GetOrderByNumberAsync(string orderNumber, CancellationToken cancellationToken = default);
    Task<Result> CancelOrderAsync(Guid orderId, CancelOrderRequestDto request, CancellationToken cancellationToken = default);
    Task<Result> UpdateOrderStatusAsync(Guid orderId, OrderStatus newStatus, string? comment = null, CancellationToken cancellationToken = default);
    Task<Result<OrderNoteDto>> AddOrderNoteAsync(Guid orderId, AddOrderNoteRequestDto request, CancellationToken cancellationToken = default);
    Task<Result<IReadOnlyList<OrderNoteDto>>> GetOrderNotesAsync(Guid orderId, bool includeInternal = false, CancellationToken cancellationToken = default);
}

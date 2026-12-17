using Shop.Domain.Common;
using Shop.Domain.Modules.Shipping;
using System.Text.Json.Serialization;

namespace Shop.Domain.Modules.Orders;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum OrderStatus
{
    PendingPayment = 1,
    Paid = 2,
    PaymentConfirmed = 2,
    Processing = 3,
    Shipped = 4,
    Delivered = 5,
    Cancelled = 6,
    Refunded = 7
}

public class Order : AggregateRoot<Guid>, IAuditableEntity, ISoftDeletable
{
    public string OrderNumber { get; private set; } = string.Empty;
    public Guid? CustomerId { get; private set; }
    public string CustomerEmail { get; private set; } = string.Empty;
    public string? CustomerPhone { get; private set; }
    public OrderStatus Status { get; private set; } = OrderStatus.PendingPayment;

    // Address Snapshots
    public OrderAddressSnapshot ShippingAddress { get; private set; } = null!;
    public OrderAddressSnapshot? BillingAddress { get; private set; }

    // Shipping & Amounts
    public Guid? ShippingMethodId { get; private set; }
    public string ShippingMethodName { get; private set; } = string.Empty;
    public decimal ShippingFee { get; private set; } = 0m;
    public decimal Subtotal { get; private set; } = 0m;
    public decimal DiscountAmount { get; private set; } = 0m;
    public string? CouponCode { get; private set; }
    public decimal TaxAmount { get; private set; } = 0m;
    public decimal TotalAmount { get; private set; } = 0m;
    public string Currency { get; private set; } = "USD";

    // Idempotency & Cancellation
    public string? IdempotencyKey { get; private set; }
    public string? Notes { get; private set; }
    public OrderCancellation? Cancellation { get; private set; }

    // Navigations
    private readonly List<OrderItem> _items = new();
    public IReadOnlyCollection<OrderItem> Items => _items;

    private readonly List<OrderStatusHistory> _statusHistory = new();
    public IReadOnlyCollection<OrderStatusHistory> StatusHistory => _statusHistory;

    private readonly List<OrderNote> _notes = new();
    public IReadOnlyCollection<OrderNote> OrderNotes => _notes;

    // Auditing
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public string? CreatedBy { get; set; }
    public DateTime? LastModifiedAtUtc { get; set; }
    public string? LastModifiedBy { get; set; }

    // Soft delete
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAtUtc { get; set; }
    public string? DeletedBy { get; set; }

    private Order() { }

    public static Order Create(
        string orderNumber,
        string customerEmail,
        OrderAddressSnapshot shippingAddress,
        string shippingMethodName,
        decimal shippingFee,
        decimal subtotal,
        decimal discountAmount,
        decimal taxAmount,
        decimal totalAmount,
        string currency = "USD",
        Guid? customerId = null,
        string? customerPhone = null,
        OrderAddressSnapshot? billingAddress = null,
        Guid? shippingMethodId = null,
        string? couponCode = null,
        string? idempotencyKey = null,
        string? notes = null,
        string? createdBy = null)
    {
        if (string.IsNullOrWhiteSpace(orderNumber)) throw new ArgumentException("Order number is required.", nameof(orderNumber));
        if (string.IsNullOrWhiteSpace(customerEmail)) throw new ArgumentException("Customer email is required.", nameof(customerEmail));
        if (shippingAddress is null) throw new ArgumentNullException(nameof(shippingAddress));

        var order = new Order
        {
            Id = Guid.NewGuid(),
            OrderNumber = orderNumber.Trim().ToUpperInvariant(),
            CustomerId = customerId,
            CustomerEmail = customerEmail.Trim().ToLowerInvariant(),
            CustomerPhone = customerPhone?.Trim(),
            Status = OrderStatus.PendingPayment,
            ShippingAddress = shippingAddress,
            BillingAddress = billingAddress ?? new OrderAddressSnapshot(
                shippingAddress.FullName,
                shippingAddress.StreetLine1,
                shippingAddress.City,
                shippingAddress.PostalCode,
                shippingAddress.Country,
                shippingAddress.PhoneNumber,
                shippingAddress.StreetLine2,
                shippingAddress.StateOrProvince),
            ShippingMethodId = shippingMethodId,
            ShippingMethodName = shippingMethodName.Trim(),
            ShippingFee = Math.Round(shippingFee, 2, MidpointRounding.AwayFromZero),
            Subtotal = Math.Round(subtotal, 2, MidpointRounding.AwayFromZero),
            DiscountAmount = Math.Round(discountAmount, 2, MidpointRounding.AwayFromZero),
            CouponCode = couponCode?.Trim().ToUpperInvariant(),
            TaxAmount = Math.Round(taxAmount, 2, MidpointRounding.AwayFromZero),
            TotalAmount = Math.Round(totalAmount, 2, MidpointRounding.AwayFromZero),
            Currency = string.IsNullOrWhiteSpace(currency) ? "USD" : currency.Trim().ToUpperInvariant(),
            IdempotencyKey = idempotencyKey?.Trim(),
            Notes = notes?.Trim(),
            CreatedAtUtc = DateTime.UtcNow,
            CreatedBy = createdBy
        };

        order._statusHistory.Add(new OrderStatusHistory(
            Guid.NewGuid(),
            order.Id,
            null,
            OrderStatus.PendingPayment,
            "Order created awaiting payment",
            createdBy));

        return order;
    }

    public static Order Create(
        string orderNumber,
        string customerEmail,
        Address shippingAddress,
        string shippingMethodName,
        decimal shippingFee,
        decimal subtotal,
        decimal discountAmount,
        decimal taxAmount,
        decimal totalAmount,
        string currency = "USD",
        Guid? customerId = null,
        string? customerPhone = null,
        Address? billingAddress = null,
        Guid? shippingMethodId = null,
        string? couponCode = null,
        string? idempotencyKey = null,
        string? notes = null,
        string? createdBy = null)
    {
        return Create(
            orderNumber,
            customerEmail,
            OrderAddressSnapshot.FromAddress(shippingAddress),
            shippingMethodName,
            shippingFee,
            subtotal,
            discountAmount,
            taxAmount,
            totalAmount,
            currency,
            customerId,
            customerPhone,
            billingAddress != null ? OrderAddressSnapshot.FromAddress(billingAddress) : null,
            shippingMethodId,
            couponCode,
            idempotencyKey,
            notes,
            createdBy);
    }

    public OrderItem AddItem(
        Guid productVariantId,
        Guid productId,
        string productName,
        string variantSku,
        decimal unitPrice,
        decimal discountAmount,
        int quantity)
    {
        var item = new OrderItem(
            Guid.NewGuid(),
            Id,
            productVariantId,
            productId,
            productName,
            variantSku,
            unitPrice,
            discountAmount,
            quantity);

        _items.Add(item);
        return item;
    }

    public OrderNote AddNote(string note, bool isCustomerVisible, string? createdBy = null)
    {
        var orderNote = new OrderNote(Guid.NewGuid(), Id, note, isCustomerVisible, createdBy);
        _notes.Add(orderNote);
        return orderNote;
    }

    public bool CanTransitionTo(OrderStatus newStatus)
    {
        if (Status == newStatus) return true;

        return (Status, newStatus) switch
        {
            (OrderStatus.PendingPayment, OrderStatus.Paid) => true,
            (OrderStatus.PendingPayment, OrderStatus.Cancelled) => true,

            (OrderStatus.Paid, OrderStatus.Processing) => true,
            (OrderStatus.Paid, OrderStatus.Shipped) => true,
            (OrderStatus.Paid, OrderStatus.Cancelled) => true,
            (OrderStatus.Paid, OrderStatus.Refunded) => true,

            (OrderStatus.Processing, OrderStatus.Shipped) => true,
            (OrderStatus.Processing, OrderStatus.Cancelled) => true,
            (OrderStatus.Processing, OrderStatus.Refunded) => true,

            (OrderStatus.Shipped, OrderStatus.Delivered) => true,
            (OrderStatus.Shipped, OrderStatus.Cancelled) => true,
            (OrderStatus.Shipped, OrderStatus.Refunded) => true,

            (OrderStatus.Delivered, OrderStatus.Refunded) => true,

            _ => false
        };
    }

    public void ChangeStatus(OrderStatus newStatus, string? comment = null, string? changedBy = null)
    {
        if (Status == newStatus) return;

        if (!CanTransitionTo(newStatus))
        {
            throw new InvalidOperationException($"Invalid order status transition from '{Status}' to '{newStatus}'.");
        }

        var prev = Status;
        Status = newStatus;
        LastModifiedAtUtc = DateTime.UtcNow;
        LastModifiedBy = changedBy;

        _statusHistory.Add(new OrderStatusHistory(
            Guid.NewGuid(),
            Id,
            prev,
            newStatus,
            comment,
            changedBy));
    }

    public void MarkAsPaid(string? paymentReference = null, string? changedBy = null)
    {
        var comment = string.IsNullOrWhiteSpace(paymentReference)
            ? "Payment confirmed successfully"
            : $"Payment confirmed with reference {paymentReference}";
        ChangeStatus(OrderStatus.Paid, comment, changedBy);
    }

    public void MarkAsProcessing(string? comment = null, string? changedBy = null)
    {
        ChangeStatus(OrderStatus.Processing, comment ?? "Order in processing and packaging", changedBy);
    }

    public void MarkAsShipped(string? trackingNumber = null, string? changedBy = null)
    {
        var comment = string.IsNullOrWhiteSpace(trackingNumber)
            ? "Order dispatched for delivery"
            : $"Order shipped with tracking number: {trackingNumber}";
        ChangeStatus(OrderStatus.Shipped, comment, changedBy);
    }

    public void MarkAsDelivered(string? comment = null, string? changedBy = null)
    {
        ChangeStatus(OrderStatus.Delivered, comment ?? "Order successfully delivered to customer", changedBy);
    }

    public void MarkAsRefunded(string reason, string? refundedBy = null)
    {
        ChangeStatus(OrderStatus.Refunded, $"Order refunded: {reason}", refundedBy);
    }

    public void Cancel(string reason, string? cancelledBy = null, bool refundRequired = false)
    {
        if (Status == OrderStatus.Delivered || Status == OrderStatus.Shipped)
        {
            throw new InvalidOperationException($"Cannot cancel order in status '{Status}'.");
        }

        Cancellation = new OrderCancellation(reason, DateTime.UtcNow, cancelledBy, refundRequired);
        ChangeStatus(OrderStatus.Cancelled, $"Cancelled: {reason}", cancelledBy);
    }
}

public class OrderItem : Entity<Guid>, ISoftDeletable
{
    public Guid OrderId { get; private set; }
    public Guid ProductVariantId { get; private set; }
    public Guid ProductId { get; private set; }
    public string ProductName { get; private set; } = string.Empty;
    public string VariantSku { get; private set; } = string.Empty;
    public decimal UnitPrice { get; private set; }
    public decimal DiscountAmount { get; private set; }
    public int Quantity { get; private set; }
    public decimal TotalPrice { get; private set; }

    // Soft delete
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAtUtc { get; set; }
    public string? DeletedBy { get; set; }

    public Order Order { get; private set; } = null!;

    private OrderItem() { }

    public OrderItem(
        Guid id,
        Guid orderId,
        Guid productVariantId,
        Guid productId,
        string productName,
        string variantSku,
        decimal unitPrice,
        decimal discountAmount,
        int quantity) : base(id)
    {
        OrderId = orderId;
        ProductVariantId = productVariantId;
        ProductId = productId;
        ProductName = productName.Trim();
        VariantSku = variantSku.Trim().ToUpperInvariant();
        UnitPrice = Math.Round(unitPrice, 2, MidpointRounding.AwayFromZero);
        DiscountAmount = Math.Round(discountAmount, 2, MidpointRounding.AwayFromZero);
        Quantity = quantity;
        TotalPrice = Math.Round(Math.Max(0m, UnitPrice - DiscountAmount) * Quantity, 2, MidpointRounding.AwayFromZero);
    }
}

public class OrderStatusHistory : Entity<Guid>, ISoftDeletable
{
    public Guid OrderId { get; private set; }
    public OrderStatus? PreviousStatus { get; private set; }
    public OrderStatus NewStatus { get; private set; }
    public string? Comment { get; private set; }
    public DateTime CreatedAtUtc { get; private set; } = DateTime.UtcNow;
    public string? CreatedBy { get; private set; }

    // Soft delete
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAtUtc { get; set; }
    public string? DeletedBy { get; set; }

    public Order Order { get; private set; } = null!;

    private OrderStatusHistory() { }

    public OrderStatusHistory(
        Guid id,
        Guid orderId,
        OrderStatus? previousStatus,
        OrderStatus newStatus,
        string? comment = null,
        string? createdBy = null) : base(id)
    {
        OrderId = orderId;
        PreviousStatus = previousStatus;
        NewStatus = newStatus;
        Comment = comment?.Trim();
        CreatedAtUtc = DateTime.UtcNow;
        CreatedBy = createdBy;
    }
}

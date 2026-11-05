using Shop.Domain.Common;

namespace Shop.Domain.Modules.Shipping;

public class Shipment : AggregateRoot<Guid>, IAuditableEntity, ISoftDeletable
{
    public Guid OrderId { get; private set; }
    public string OrderNumber { get; private set; } = string.Empty;
    public Guid ShippingMethodId { get; private set; }
    public string ShippingMethodName { get; private set; } = string.Empty;
    public string Carrier { get; private set; } = string.Empty;
    public string TrackingNumber { get; private set; } = string.Empty;
    public string? TrackingUrl { get; private set; }
    public ShippingStatus Status { get; private set; } = ShippingStatus.Pending;
    public DateTime? ShippedAtUtc { get; private set; }
    public DateTime? EstimatedDeliveryDateUtc { get; private set; }
    public DateTime? DeliveredAtUtc { get; private set; }
    public string? Notes { get; private set; }

    // Navigations
    private readonly List<ShipmentItem> _items = new();
    public IReadOnlyCollection<ShipmentItem> Items => _items;

    // Auditing
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public string? CreatedBy { get; set; }
    public DateTime? LastModifiedAtUtc { get; set; }
    public string? LastModifiedBy { get; set; }

    // Soft delete
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAtUtc { get; set; }
    public string? DeletedBy { get; set; }

    private Shipment() { }

    public static Shipment Create(
        Guid orderId,
        string orderNumber,
        Guid shippingMethodId,
        string shippingMethodName,
        string carrier,
        string trackingNumber,
        string? trackingUrl = null,
        DateTime? estimatedDeliveryDateUtc = null,
        string? notes = null)
    {
        if (orderId == Guid.Empty) throw new ArgumentException("OrderId is required.", nameof(orderId));
        if (string.IsNullOrWhiteSpace(orderNumber)) throw new ArgumentException("OrderNumber is required.", nameof(orderNumber));
        if (string.IsNullOrWhiteSpace(carrier)) throw new ArgumentException("Carrier is required.", nameof(carrier));
        if (string.IsNullOrWhiteSpace(trackingNumber)) throw new ArgumentException("Tracking number is required.", nameof(trackingNumber));

        return new Shipment
        {
            Id = Guid.NewGuid(),
            OrderId = orderId,
            OrderNumber = orderNumber.Trim().ToUpperInvariant(),
            ShippingMethodId = shippingMethodId,
            ShippingMethodName = shippingMethodName.Trim(),
            Carrier = carrier.Trim(),
            TrackingNumber = trackingNumber.Trim().ToUpperInvariant(),
            TrackingUrl = trackingUrl?.Trim(),
            Status = ShippingStatus.Pending,
            EstimatedDeliveryDateUtc = estimatedDeliveryDateUtc,
            Notes = notes?.Trim(),
            CreatedAtUtc = DateTime.UtcNow
        };
    }

    public ShipmentItem AddItem(
        Guid orderItemId,
        Guid productVariantId,
        string sku,
        string productName,
        int quantity)
    {
        if (quantity <= 0) throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity must be greater than zero.");

        var item = new ShipmentItem(
            Guid.NewGuid(),
            Id,
            orderItemId,
            productVariantId,
            sku,
            productName,
            quantity);

        _items.Add(item);
        LastModifiedAtUtc = DateTime.UtcNow;
        return item;
    }

    public void MarkAsReadyForPickup()
    {
        Status = ShippingStatus.ReadyForPickup;
        LastModifiedAtUtc = DateTime.UtcNow;
    }

    public void MarkAsInTransit(string? carrier = null, string? trackingNumber = null, string? trackingUrl = null)
    {
        Status = ShippingStatus.InTransit;
        ShippedAtUtc ??= DateTime.UtcNow;
        if (!string.IsNullOrWhiteSpace(carrier)) Carrier = carrier.Trim();
        if (!string.IsNullOrWhiteSpace(trackingNumber)) TrackingNumber = trackingNumber.Trim().ToUpperInvariant();
        if (!string.IsNullOrWhiteSpace(trackingUrl)) TrackingUrl = trackingUrl.Trim();
        LastModifiedAtUtc = DateTime.UtcNow;
    }

    public void MarkAsOutForDelivery()
    {
        Status = ShippingStatus.OutForDelivery;
        LastModifiedAtUtc = DateTime.UtcNow;
    }

    public void MarkAsDelivered(string? notes = null)
    {
        Status = ShippingStatus.Delivered;
        DeliveredAtUtc = DateTime.UtcNow;
        if (!string.IsNullOrWhiteSpace(notes)) Notes = notes.Trim();
        LastModifiedAtUtc = DateTime.UtcNow;
    }

    public void MarkAsFailedDelivery(string reason)
    {
        Status = ShippingStatus.FailedDelivery;
        Notes = $"Delivery failed: {reason.Trim()}";
        LastModifiedAtUtc = DateTime.UtcNow;
    }

    public void MarkAsReturned(string reason)
    {
        Status = ShippingStatus.Returned;
        Notes = $"Package returned: {reason.Trim()}";
        LastModifiedAtUtc = DateTime.UtcNow;
    }
}

public class ShipmentItem : Entity<Guid>, ISoftDeletable
{
    public Guid ShipmentId { get; private set; }
    public Guid OrderItemId { get; private set; }
    public Guid ProductVariantId { get; private set; }
    public string Sku { get; private set; } = string.Empty;
    public string ProductName { get; private set; } = string.Empty;
    public int Quantity { get; private set; }

    // Soft delete
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAtUtc { get; set; }
    public string? DeletedBy { get; set; }

    public Shipment Shipment { get; private set; } = null!;

    private ShipmentItem() { }

    public ShipmentItem(
        Guid id,
        Guid shipmentId,
        Guid orderItemId,
        Guid productVariantId,
        string sku,
        string productName,
        int quantity) : base(id)
    {
        ShipmentId = shipmentId;
        OrderItemId = orderItemId;
        ProductVariantId = productVariantId;
        Sku = sku.Trim().ToUpperInvariant();
        ProductName = productName.Trim();
        Quantity = quantity;
    }
}

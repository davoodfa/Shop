using Shop.Domain.Common;

namespace Shop.Domain.Modules.Inventory;

public enum StockReservationStatus
{
    Active = 1,
    Committed = 2,
    Released = 3,
    Expired = 4
}

public class StockReservation : Entity<Guid>, IAuditableEntity
{
    public Guid StockItemId { get; private set; }
    public Guid ProductVariantId { get; private set; }
    public Guid WarehouseId { get; private set; }
    public int Quantity { get; private set; }
    public string ReferenceType { get; private set; } = "Cart";
    public string ReferenceId { get; private set; } = string.Empty;
    public DateTime ExpiresAtUtc { get; private set; }
    public StockReservationStatus Status { get; private set; } = StockReservationStatus.Active;

    // Auditing
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public string? CreatedBy { get; set; }
    public DateTime? LastModifiedAtUtc { get; set; }
    public string? LastModifiedBy { get; set; }

    private StockReservation() { }

    public static StockReservation Create(
        Guid stockItemId,
        Guid productVariantId,
        Guid warehouseId,
        int quantity,
        string referenceType,
        string referenceId,
        DateTime expiresAtUtc)
    {
        if (quantity <= 0) throw new ArgumentOutOfRangeException(nameof(quantity), "Reservation quantity must be greater than zero.");
        if (string.IsNullOrWhiteSpace(referenceId)) throw new ArgumentException("Reference ID is required.", nameof(referenceId));

        return new StockReservation
        {
            Id = Guid.NewGuid(),
            StockItemId = stockItemId,
            ProductVariantId = productVariantId,
            WarehouseId = warehouseId,
            Quantity = quantity,
            ReferenceType = string.IsNullOrWhiteSpace(referenceType) ? "Cart" : referenceType.Trim(),
            ReferenceId = referenceId.Trim(),
            ExpiresAtUtc = expiresAtUtc,
            Status = StockReservationStatus.Active,
            CreatedAtUtc = DateTime.UtcNow
        };
    }

    public void Commit()
    {
        if (Status != StockReservationStatus.Active)
        {
            throw new InvalidOperationException($"Cannot commit reservation with status '{Status}'. Only active reservations can be committed.");
        }

        Status = StockReservationStatus.Committed;
        LastModifiedAtUtc = DateTime.UtcNow;
    }

    public void Release()
    {
        if (Status != StockReservationStatus.Active)
        {
            throw new InvalidOperationException($"Cannot release reservation with status '{Status}'. Only active reservations can be released.");
        }

        Status = StockReservationStatus.Released;
        LastModifiedAtUtc = DateTime.UtcNow;
    }

    public void Expire()
    {
        if (Status == StockReservationStatus.Active)
        {
            Status = StockReservationStatus.Expired;
            LastModifiedAtUtc = DateTime.UtcNow;
        }
    }
}

using Shop.Domain.Common;

namespace Shop.Domain.Modules.Inventory;

public enum StockMovementStatus
{
    Pending = 1,
    Completed = 2,
    Cancelled = 3
}

public class StockMovement : Entity<Guid>, IAuditableEntity, ISoftDeletable
{
    public Guid ProductVariantId { get; private set; }
    public Guid SourceWarehouseId { get; private set; }
    public Guid DestinationWarehouseId { get; private set; }
    public int Quantity { get; private set; }
    public StockMovementStatus Status { get; private set; } = StockMovementStatus.Pending;
    public string ReferenceNumber { get; private set; } = string.Empty;
    public string? Notes { get; private set; }

    // Auditing
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public string? CreatedBy { get; set; }
    public DateTime? LastModifiedAtUtc { get; set; }
    public string? LastModifiedBy { get; set; }

    // Soft delete
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAtUtc { get; set; }
    public string? DeletedBy { get; set; }

    private StockMovement() { }

    public static StockMovement Create(
        Guid productVariantId,
        Guid sourceWarehouseId,
        Guid destinationWarehouseId,
        int quantity,
        string referenceNumber,
        string? notes = null)
    {
        if (sourceWarehouseId == destinationWarehouseId)
        {
            throw new ArgumentException("Source and destination warehouses cannot be the same.");
        }
        if (quantity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(quantity), "Movement quantity must be greater than zero.");
        }
        if (string.IsNullOrWhiteSpace(referenceNumber))
        {
            throw new ArgumentException("Reference number is required.", nameof(referenceNumber));
        }

        return new StockMovement
        {
            Id = Guid.NewGuid(),
            ProductVariantId = productVariantId,
            SourceWarehouseId = sourceWarehouseId,
            DestinationWarehouseId = destinationWarehouseId,
            Quantity = quantity,
            Status = StockMovementStatus.Pending,
            ReferenceNumber = referenceNumber.Trim(),
            Notes = notes?.Trim(),
            CreatedAtUtc = DateTime.UtcNow
        };
    }

    public void Complete()
    {
        if (Status != StockMovementStatus.Pending)
        {
            throw new InvalidOperationException($"Cannot complete movement with status '{Status}'.");
        }

        Status = StockMovementStatus.Completed;
        LastModifiedAtUtc = DateTime.UtcNow;
    }

    public void Cancel()
    {
        if (Status != StockMovementStatus.Pending)
        {
            throw new InvalidOperationException($"Cannot cancel movement with status '{Status}'.");
        }

        Status = StockMovementStatus.Cancelled;
        LastModifiedAtUtc = DateTime.UtcNow;
    }
}

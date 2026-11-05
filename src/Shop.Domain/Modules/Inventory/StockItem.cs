using Shop.Domain.Common;

namespace Shop.Domain.Modules.Inventory;

public class StockItem : Entity<Guid>, IConcurrencyToken, IAuditableEntity, ISoftDeletable
{
    public Guid ProductVariantId { get; private set; }
    public Guid WarehouseId { get; private set; }
    public string Sku { get; private set; } = string.Empty;
    public int QuantityOnHand { get; private set; } = 0;
    public int QuantityReserved { get; private set; } = 0;
    public int ReorderPoint { get; private set; } = 0;
    public bool AllowNegativeStock { get; private set; } = false;
    public byte[]? RowVersion { get; set; }

    // Navigation
    public Warehouse Warehouse { get; private set; } = null!;

    // Calculated Available Stock
    public int QuantityAvailable => QuantityOnHand - QuantityReserved;

    // Auditing
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public string? CreatedBy { get; set; }
    public DateTime? LastModifiedAtUtc { get; set; }
    public string? LastModifiedBy { get; set; }

    // Soft delete
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAtUtc { get; set; }
    public string? DeletedBy { get; set; }

    private StockItem() { }

    public static StockItem Create(
        Guid productVariantId,
        Guid warehouseId,
        string sku,
        int initialQuantityOnHand = 0,
        int reorderPoint = 0,
        bool allowNegativeStock = false)
    {
        if (string.IsNullOrWhiteSpace(sku)) throw new ArgumentException("SKU is required.", nameof(sku));
        if (!allowNegativeStock && initialQuantityOnHand < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(initialQuantityOnHand), "Initial stock cannot be negative unless negative stock is explicitly permitted.");
        }

        return new StockItem
        {
            Id = Guid.NewGuid(),
            ProductVariantId = productVariantId,
            WarehouseId = warehouseId,
            Sku = sku.Trim().ToUpperInvariant(),
            QuantityOnHand = initialQuantityOnHand,
            QuantityReserved = 0,
            ReorderPoint = Math.Max(0, reorderPoint),
            AllowNegativeStock = allowNegativeStock,
            CreatedAtUtc = DateTime.UtcNow
        };
    }

    public void Reserve(int quantity)
    {
        if (quantity <= 0) throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity to reserve must be greater than zero.");

        if (!AllowNegativeStock && QuantityAvailable < quantity)
        {
            throw new InvalidOperationException($"Insufficient available stock. Available: {QuantityAvailable}, Requested: {quantity}.");
        }

        QuantityReserved += quantity;
        LastModifiedAtUtc = DateTime.UtcNow;
    }

    public void ReleaseReservation(int quantity)
    {
        if (quantity <= 0) throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity to release must be greater than zero.");

        QuantityReserved = Math.Max(0, QuantityReserved - quantity);
        LastModifiedAtUtc = DateTime.UtcNow;
    }

    public void CommitReservation(int quantity)
    {
        if (quantity <= 0) throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity to commit must be greater than zero.");

        QuantityReserved = Math.Max(0, QuantityReserved - quantity);
        QuantityOnHand -= quantity;
        LastModifiedAtUtc = DateTime.UtcNow;
    }

    public void ReceiveStock(int quantity)
    {
        if (quantity <= 0) throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity received must be greater than zero.");

        QuantityOnHand += quantity;
        LastModifiedAtUtc = DateTime.UtcNow;
    }

    public void AdjustQuantity(int newQuantityOnHand)
    {
        if (!AllowNegativeStock && newQuantityOnHand < 0)
        {
            throw new InvalidOperationException("Negative stock is not permitted.");
        }

        if (!AllowNegativeStock && (newQuantityOnHand - QuantityReserved) < 0)
        {
            throw new InvalidOperationException($"Adjusted stock ({newQuantityOnHand}) cannot be less than actively reserved stock ({QuantityReserved}).");
        }

        QuantityOnHand = newQuantityOnHand;
        LastModifiedAtUtc = DateTime.UtcNow;
    }

    public void DispatchStock(int quantity)
    {
        if (quantity <= 0) throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity dispatched must be greater than zero.");

        if (!AllowNegativeStock && QuantityOnHand < quantity)
        {
            throw new InvalidOperationException($"Insufficient physical stock. On hand: {QuantityOnHand}, Dispatched: {quantity}.");
        }

        QuantityOnHand -= quantity;
        LastModifiedAtUtc = DateTime.UtcNow;
    }

    public void ConfigureReorder(int reorderPoint, bool allowNegativeStock)
    {
        ReorderPoint = Math.Max(0, reorderPoint);
        AllowNegativeStock = allowNegativeStock;
        LastModifiedAtUtc = DateTime.UtcNow;
    }
}

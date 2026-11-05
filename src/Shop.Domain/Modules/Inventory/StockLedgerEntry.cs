using Shop.Domain.Common;

namespace Shop.Domain.Modules.Inventory;

public enum StockLedgerEntryType
{
    PurchaseReceipt = 1,
    PhysicalAdjustment = 2,
    ReservationPlaced = 3,
    ReservationReleased = 4,
    ReservationCommitted = 5,
    ShipmentDispatched = 6,
    MovementTransferIn = 7,
    MovementTransferOut = 8,
    CustomerReturn = 9
}

public class StockLedgerEntry : Entity<Guid>
{
    public Guid StockItemId { get; private set; }
    public Guid WarehouseId { get; private set; }
    public Guid ProductVariantId { get; private set; }
    public string Sku { get; private set; } = string.Empty;
    public StockLedgerEntryType EntryType { get; private set; }
    public int QuantityChange { get; private set; }
    public int QuantityOnHandAfter { get; private set; }
    public int QuantityReservedAfter { get; private set; }
    public int QuantityAvailableAfter { get; private set; }
    public string? ReferenceType { get; private set; }
    public string? ReferenceId { get; private set; }
    public string Reason { get; private set; } = string.Empty;
    public string? UserId { get; private set; }
    public DateTime CreatedAtUtc { get; private set; } = DateTime.UtcNow;

    private StockLedgerEntry() { }

    public static StockLedgerEntry Create(
        Guid stockItemId,
        Guid warehouseId,
        Guid productVariantId,
        string sku,
        StockLedgerEntryType entryType,
        int quantityChange,
        int quantityOnHandAfter,
        int quantityReservedAfter,
        string? referenceType,
        string? referenceId,
        string reason,
        string? userId = null)
    {
        return new StockLedgerEntry
        {
            Id = Guid.NewGuid(),
            StockItemId = stockItemId,
            WarehouseId = warehouseId,
            ProductVariantId = productVariantId,
            Sku = sku.Trim().ToUpperInvariant(),
            EntryType = entryType,
            QuantityChange = quantityChange,
            QuantityOnHandAfter = quantityOnHandAfter,
            QuantityReservedAfter = quantityReservedAfter,
            QuantityAvailableAfter = quantityOnHandAfter - quantityReservedAfter,
            ReferenceType = referenceType?.Trim(),
            ReferenceId = referenceId?.Trim(),
            Reason = string.IsNullOrWhiteSpace(reason) ? "Stock operation" : reason.Trim(),
            UserId = userId,
            CreatedAtUtc = DateTime.UtcNow
        };
    }
}

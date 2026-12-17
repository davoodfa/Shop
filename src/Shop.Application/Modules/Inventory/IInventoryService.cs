using Shop.Application.Common;

namespace Shop.Application.Modules.Inventory;

public interface IInventoryService
{
    // Warehouse Operations
    Task<Result<IReadOnlyList<WarehouseDto>>> GetWarehousesAsync(bool includeInactive = false, CancellationToken cancellationToken = default);
    Task<Result<WarehouseDto>> GetWarehouseByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Result<WarehouseDto>> CreateWarehouseAsync(CreateWarehouseRequestDto request, CancellationToken cancellationToken = default);
    Task<Result<WarehouseDto>> UpdateWarehouseAsync(Guid id, UpdateWarehouseRequestDto request, CancellationToken cancellationToken = default);
    Task<Result> DeleteWarehouseAsync(Guid id, CancellationToken cancellationToken = default);

    // Stock Management
    Task<Result<PagedList<AdminStockItemDto>>> GetStocksAsync(AdminStockQueryFilter filter, CancellationToken cancellationToken = default);
    Task<Result<int>> EnsureAllVariantsHaveStockItemAsync(Guid? warehouseId = null, CancellationToken cancellationToken = default);
    Task<Result<StockSummaryDto>> GetStockSummaryAsync(Guid productVariantId, CancellationToken cancellationToken = default);
    Task<Result<StockItemDto>> GetStockItemAsync(Guid productVariantId, Guid warehouseId, CancellationToken cancellationToken = default);
    Task<Result<StockItemDto>> ReceiveStockAsync(Guid productVariantId, Guid? warehouseId, StockReceiveRequestDto request, CancellationToken cancellationToken = default);
    Task<Result<StockItemDto>> AdjustStockAsync(Guid stockItemId, StockAdjustmentRequestDto request, CancellationToken cancellationToken = default);

    // Reservation Management (Concurrency-Safe)
    Task<Result<StockReservationDto>> ReserveStockAsync(StockReservationRequestDto request, CancellationToken cancellationToken = default);
    Task<Result> CommitReservationAsync(Guid reservationId, CancellationToken cancellationToken = default);
    Task<Result> ReleaseReservationAsync(Guid reservationId, CancellationToken cancellationToken = default);
    Task<Result<int>> ReleaseExpiredReservationsAsync(CancellationToken cancellationToken = default);

    // Movements
    Task<Result<StockMovementDto>> CreateStockMovementAsync(StockMovementRequestDto request, CancellationToken cancellationToken = default);
    Task<Result<StockMovementDto>> CompleteStockMovementAsync(Guid movementId, CancellationToken cancellationToken = default);

    // Audit Ledger
    Task<Result<PagedList<StockLedgerEntryDto>>> GetLedgerEntriesAsync(Guid? productVariantId = null, Guid? warehouseId = null, int pageNumber = 1, int pageSize = 50, CancellationToken cancellationToken = default);
}

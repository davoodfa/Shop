using Shop.Domain.Modules.Inventory;

namespace Shop.Application.Modules.Inventory;

// Warehouses
public record WarehouseDto(
    Guid Id,
    string Code,
    string Name,
    string? Address,
    bool IsActive,
    bool IsDefault);

public record CreateWarehouseRequestDto(
    string Code,
    string Name,
    string? Address = null,
    bool IsDefault = false);

public record UpdateWarehouseRequestDto(
    string Code,
    string Name,
    string? Address,
    bool IsDefault,
    bool IsActive);

// Stock Items
public record StockItemDto(
    Guid Id,
    Guid ProductVariantId,
    string Sku,
    Guid WarehouseId,
    string WarehouseName,
    int QuantityOnHand,
    int QuantityReserved,
    int QuantityAvailable,
    int ReorderPoint,
    bool AllowNegativeStock);

public record AdminStockItemDto(
    Guid Id,
    Guid ProductVariantId,
    Guid ProductId,
    string ProductName,
    string? VariantName,
    string Sku,
    Guid WarehouseId,
    string WarehouseName,
    string? MainImageUrl,
    int QuantityOnHand,
    int QuantityReserved,
    int QuantityAvailable,
    int ReorderPoint,
    bool AllowNegativeStock,
    string StockStatus);

public record AdminStockQueryFilter(
    string? Search = null,
    Guid? WarehouseId = null,
    int PageNumber = 1,
    int PageSize = 50);

public record StockSummaryDto(
    Guid ProductVariantId,
    string Sku,
    int TotalOnHand,
    int TotalReserved,
    int TotalAvailable,
    IReadOnlyList<StockItemDto> Warehouses);

public record StockAdjustmentRequestDto(
    int? NewQuantityOnHand = null,
    string Reason = "",
    int? QuantityDelta = null,
    bool AllowNegative = false);

public record StockReceiveRequestDto(
    int Quantity,
    string Reason);

// Stock Reservations
public record StockReservationRequestDto(
    Guid ProductVariantId,
    int Quantity,
    string ReferenceType = "Cart",
    string? ReferenceId = null,
    Guid? WarehouseId = null,
    int ExpiryMinutes = 15);

public record StockReservationDto(
    Guid Id,
    Guid ProductVariantId,
    Guid WarehouseId,
    int Quantity,
    string ReferenceType,
    string ReferenceId,
    DateTime ExpiresAtUtc,
    StockReservationStatus Status);

// Stock Movements
public record StockMovementRequestDto(
    Guid ProductVariantId,
    Guid SourceWarehouseId,
    Guid DestinationWarehouseId,
    int Quantity,
    string ReferenceNumber,
    string? Notes = null);

public record StockMovementDto(
    Guid Id,
    Guid ProductVariantId,
    Guid SourceWarehouseId,
    Guid DestinationWarehouseId,
    int Quantity,
    StockMovementStatus Status,
    string ReferenceNumber,
    string? Notes,
    DateTime CreatedAtUtc);

// Stock Ledger
public record StockLedgerEntryDto(
    Guid Id,
    Guid StockItemId,
    Guid WarehouseId,
    Guid ProductVariantId,
    string Sku,
    StockLedgerEntryType EntryType,
    int QuantityChange,
    int QuantityOnHandAfter,
    int QuantityReservedAfter,
    int QuantityAvailableAfter,
    string? ReferenceType,
    string? ReferenceId,
    string Reason,
    string? UserId,
    DateTime CreatedAtUtc);

using System.Collections.Concurrent;
using Microsoft.EntityFrameworkCore;
using Shop.Application.Common;
using Shop.Application.Modules.Inventory;
using Shop.Domain.Modules.Inventory;
using Shop.Infrastructure.Persistence;

namespace Shop.Infrastructure.Services;

public class InventoryService : IInventoryService
{
    private readonly ShopDbContext _context;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly ICurrentUserService _currentUserService;

    // Per-variant semaphore to guarantee concurrency safety under high parallel load
    private static readonly ConcurrentDictionary<Guid, SemaphoreSlim> _variantLocks = new();

    public InventoryService(
        ShopDbContext context,
        IDateTimeProvider dateTimeProvider,
        ICurrentUserService currentUserService)
    {
        _context = context;
        _dateTimeProvider = dateTimeProvider;
        _currentUserService = currentUserService;
    }

    #region Warehouse Operations
    public async Task<Result<IReadOnlyList<WarehouseDto>>> GetWarehousesAsync(bool includeInactive = false, CancellationToken cancellationToken = default)
    {
        var query = _context.Warehouses.AsNoTracking();
        if (!includeInactive)
        {
            query = query.Where(w => w.IsActive);
        }

        var warehouses = await query
            .OrderByDescending(w => w.IsDefault)
            .ThenBy(w => w.Name)
            .Select(w => new WarehouseDto(w.Id, w.Code, w.Name, w.Address, w.IsActive, w.IsDefault))
            .ToListAsync(cancellationToken);

        return Result.Success<IReadOnlyList<WarehouseDto>>(warehouses);
    }

    public async Task<Result<WarehouseDto>> GetWarehouseByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var warehouse = await _context.Warehouses
            .AsNoTracking()
            .Where(w => w.Id == id)
            .Select(w => new WarehouseDto(w.Id, w.Code, w.Name, w.Address, w.IsActive, w.IsDefault))
            .FirstOrDefaultAsync(cancellationToken);

        if (warehouse is null)
        {
            return Error.NotFound("Warehouse.NotFound", $"Warehouse with id '{id}' was not found.");
        }

        return Result<WarehouseDto>.Success(warehouse);
    }

    public async Task<Result<WarehouseDto>> CreateWarehouseAsync(CreateWarehouseRequestDto request, CancellationToken cancellationToken = default)
    {
        var normalizedCode = request.Code.Trim().ToUpperInvariant();
        var exists = await _context.Warehouses.AnyAsync(w => w.Code == normalizedCode, cancellationToken);
        if (exists)
        {
            return Error.Conflict("Warehouse.DuplicateCode", $"Warehouse code '{normalizedCode}' already exists.");
        }

        var isFirstWarehouse = !await _context.Warehouses.AnyAsync(cancellationToken);
        var isDefault = request.IsDefault || isFirstWarehouse;

        if (isDefault)
        {
            var currentDefaults = await _context.Warehouses.Where(w => w.IsDefault).ToListAsync(cancellationToken);
            foreach (var w in currentDefaults) w.SetDefault(false);
        }

        var warehouse = Warehouse.Create(request.Code, request.Name, request.Address, isDefault);
        _context.Warehouses.Add(warehouse);
        await _context.SaveChangesAsync(cancellationToken);

        return await GetWarehouseByIdAsync(warehouse.Id, cancellationToken);
    }

    public async Task<Result<WarehouseDto>> UpdateWarehouseAsync(Guid id, UpdateWarehouseRequestDto request, CancellationToken cancellationToken = default)
    {
        var warehouse = await _context.Warehouses.FirstOrDefaultAsync(w => w.Id == id, cancellationToken);
        if (warehouse is null)
        {
            return Error.NotFound("Warehouse.NotFound", $"Warehouse with id '{id}' was not found.");
        }

        var normalizedCode = request.Code.Trim().ToUpperInvariant();
        var exists = await _context.Warehouses.AnyAsync(w => w.Code == normalizedCode && w.Id != id, cancellationToken);
        if (exists)
        {
            return Error.Conflict("Warehouse.DuplicateCode", $"Warehouse code '{normalizedCode}' already exists.");
        }

        if (request.IsDefault && !warehouse.IsDefault)
        {
            var currentDefaults = await _context.Warehouses.Where(w => w.IsDefault && w.Id != id).ToListAsync(cancellationToken);
            foreach (var w in currentDefaults) w.SetDefault(false);
        }

        warehouse.Update(request.Code, request.Name, request.Address, request.IsDefault, request.IsActive);
        await _context.SaveChangesAsync(cancellationToken);

        return await GetWarehouseByIdAsync(warehouse.Id, cancellationToken);
    }

    public async Task<Result> DeleteWarehouseAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var warehouse = await _context.Warehouses.FirstOrDefaultAsync(w => w.Id == id, cancellationToken);
        if (warehouse is null)
        {
            return Error.NotFound("Warehouse.NotFound", $"Warehouse with id '{id}' was not found.");
        }

        var hasStock = await _context.StockItems.AnyAsync(s => s.WarehouseId == id && s.QuantityOnHand > 0, cancellationToken);
        if (hasStock)
        {
            return Error.Validation("Warehouse.HasStock", "Cannot delete a warehouse that contains physical inventory.");
        }

        _context.Warehouses.Remove(warehouse);
        await _context.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
    #endregion

    #region Stock Management
    public async Task<Result<PagedList<AdminStockItemDto>>> GetStocksAsync(AdminStockQueryFilter filter, CancellationToken cancellationToken = default)
    {
        var targetWarehouse = await ResolveWarehouseAsync(filter.WarehouseId, cancellationToken);
        if (targetWarehouse is null)
        {
            return Error.NotFound("Warehouse.NotFound", "No active warehouse found.");
        }

        // 1. Ensure any active variants missing stock items in the target warehouse get initialized (0 qty)
        await EnsureAllVariantsHaveStockItemAsync(targetWarehouse.Id, cancellationToken);

        // 2. Query products and their variants
        var baseQuery = _context.ProductVariants
            .AsNoTracking()
            .Where(v => !v.IsDeleted && !v.Product.IsDeleted);

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var q = filter.Search.Trim().ToLower();
            baseQuery = baseQuery.Where(v => v.Sku.ToLower().Contains(q) || v.Product.Name.ToLower().Contains(q));
        }

        // Also check if any products exist without variants
        var noVariantProductsQuery = _context.Products
            .AsNoTracking()
            .Where(p => !p.IsDeleted && !p.Variants.Any(v => !v.IsDeleted));

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var q = filter.Search.Trim().ToLower();
            noVariantProductsQuery = noVariantProductsQuery.Where(p => p.Name.ToLower().Contains(q));
        }

        var variantsCount = await baseQuery.CountAsync(cancellationToken);
        var noVariantsCount = await noVariantProductsQuery.CountAsync(cancellationToken);
        var totalCount = variantsCount + noVariantsCount;

        var pageNumber = Math.Max(1, filter.PageNumber);
        var pageSize = Math.Clamp(filter.PageSize, 1, 200);

        // Fetch variants for this page
        var variants = await baseQuery
            .Include(v => v.Product).ThenInclude(p => p.Images)
            .Include(v => v.VariantAttributes).ThenInclude(va => va.AttributeValue)
            .OrderBy(v => v.Product.Name)
            .ThenBy(v => v.Sku)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var variantIds = variants.Select(v => v.Id).ToList();

        var stockItems = await _context.StockItems
            .AsNoTracking()
            .Where(s => s.WarehouseId == targetWarehouse.Id && variantIds.Contains(s.ProductVariantId) && !s.IsDeleted)
            .ToDictionaryAsync(s => s.ProductVariantId, cancellationToken);

        var resultList = new List<AdminStockItemDto>();

        foreach (var v in variants)
        {
            stockItems.TryGetValue(v.Id, out var stock);

            var onHand = stock?.QuantityOnHand ?? 0;
            var reserved = stock?.QuantityReserved ?? 0;
            var available = onHand - reserved;
            var reorderPoint = stock?.ReorderPoint ?? 0;
            var allowNegative = stock?.AllowNegativeStock ?? false;
            var stockItemId = stock?.Id ?? Guid.Empty;

            var variantName = v.VariantAttributes.Count > 0
                ? string.Join(" / ", v.VariantAttributes.Select(va => va.AttributeValue.Value))
                : "تک‌محصول (اصلی)";

            var mainImageUrl = v.Product.Images.FirstOrDefault(i => i.IsMain)?.Url
                ?? v.Product.Images.OrderBy(i => i.DisplayOrder).FirstOrDefault()?.Url;

            string stockStatus;
            if (available <= 0)
            {
                stockStatus = "OutOfStock";
            }
            else if (available <= (reorderPoint > 0 ? reorderPoint : 5))
            {
                stockStatus = "LowStock";
            }
            else
            {
                stockStatus = "InStock";
            }

            resultList.Add(new AdminStockItemDto(
                stockItemId,
                v.Id,
                v.ProductId,
                v.Product.Name,
                variantName,
                v.Sku,
                targetWarehouse.Id,
                targetWarehouse.Name,
                mainImageUrl,
                onHand,
                reserved,
                available,
                reorderPoint,
                allowNegative,
                stockStatus));
        }

        // If there are products without variants and remaining slots in page
        if (noVariantsCount > 0 && resultList.Count < pageSize)
        {
            var remainingSlots = pageSize - resultList.Count;
            var skipNoVariants = Math.Max(0, (pageNumber - 1) * pageSize - variantsCount);

            var noVariantProducts = await noVariantProductsQuery
                .Include(p => p.Images)
                .OrderBy(p => p.Name)
                .Skip(skipNoVariants)
                .Take(remainingSlots)
                .ToListAsync(cancellationToken);

            foreach (var p in noVariantProducts)
            {
                var mainImageUrl = p.Images.FirstOrDefault(i => i.IsMain)?.Url
                    ?? p.Images.OrderBy(i => i.DisplayOrder).FirstOrDefault()?.Url;

                resultList.Add(new AdminStockItemDto(
                    Guid.Empty,
                    Guid.Empty,
                    p.Id,
                    p.Name,
                    "فاقد تنوع (نیازمند تعریف تنوع)",
                    "---",
                    targetWarehouse.Id,
                    targetWarehouse.Name,
                    mainImageUrl,
                    0,
                    0,
                    0,
                    0,
                    false,
                    "NoVariant"));
            }
        }

        var pagedList = new PagedList<AdminStockItemDto>(resultList, totalCount, pageNumber, pageSize);
        return Result<PagedList<AdminStockItemDto>>.Success(pagedList);
    }

    public async Task<Result<int>> EnsureAllVariantsHaveStockItemAsync(Guid? warehouseId = null, CancellationToken cancellationToken = default)
    {
        var targetWarehouse = await ResolveWarehouseAsync(warehouseId, cancellationToken);
        if (targetWarehouse is null)
        {
            return Error.NotFound("Warehouse.NotFound", "No warehouse found to link stock items.");
        }

        var activeVariants = await _context.ProductVariants
            .Where(v => !v.IsDeleted && !v.Product.IsDeleted)
            .Select(v => new { v.Id, v.Sku })
            .ToListAsync(cancellationToken);

        var existingVariantIdsInWarehouse = await _context.StockItems
            .Where(s => s.WarehouseId == targetWarehouse.Id && !s.IsDeleted)
            .Select(s => s.ProductVariantId)
            .Distinct()
            .ToListAsync(cancellationToken);

        var missingVariants = activeVariants
            .Where(v => !existingVariantIdsInWarehouse.Contains(v.Id))
            .ToList();

        if (missingVariants.Count == 0)
        {
            return Result<int>.Success(0);
        }

        var newItems = new List<StockItem>();
        foreach (var variant in missingVariants)
        {
            var item = StockItem.Create(
                productVariantId: variant.Id,
                warehouseId: targetWarehouse.Id,
                sku: variant.Sku,
                initialQuantityOnHand: 0,
                reorderPoint: 0,
                allowNegativeStock: false);

            newItems.Add(item);
        }

        _context.StockItems.AddRange(newItems);
        await _context.SaveChangesAsync(cancellationToken);

        return Result<int>.Success(newItems.Count);
    }

    public async Task<Result<StockSummaryDto>> GetStockSummaryAsync(Guid productVariantId, CancellationToken cancellationToken = default)
    {
        var variant = await _context.ProductVariants.AsNoTracking().FirstOrDefaultAsync(v => v.Id == productVariantId, cancellationToken);
        if (variant is null)
        {
            return Error.NotFound("Stock.VariantNotFound", $"Variant with id '{productVariantId}' was not found.");
        }

        var stockItems = await _context.StockItems
            .AsNoTracking()
            .Include(s => s.Warehouse)
            .Where(s => s.ProductVariantId == productVariantId)
            .Select(s => new StockItemDto(
                s.Id,
                s.ProductVariantId,
                s.Sku,
                s.WarehouseId,
                s.Warehouse.Name,
                s.QuantityOnHand,
                s.QuantityReserved,
                s.QuantityAvailable,
                s.ReorderPoint,
                s.AllowNegativeStock))
            .ToListAsync(cancellationToken);

        var totalOnHand = stockItems.Sum(s => s.QuantityOnHand);
        var totalReserved = stockItems.Sum(s => s.QuantityReserved);
        var totalAvailable = totalOnHand - totalReserved;

        var summary = new StockSummaryDto(
            productVariantId,
            variant.Sku,
            totalOnHand,
            totalReserved,
            totalAvailable,
            stockItems);

        return Result<StockSummaryDto>.Success(summary);
    }

    public async Task<Result<StockItemDto>> GetStockItemAsync(Guid productVariantId, Guid warehouseId, CancellationToken cancellationToken = default)
    {
        var stockItem = await _context.StockItems
            .AsNoTracking()
            .Include(s => s.Warehouse)
            .Where(s => s.ProductVariantId == productVariantId && s.WarehouseId == warehouseId)
            .Select(s => new StockItemDto(
                s.Id,
                s.ProductVariantId,
                s.Sku,
                s.WarehouseId,
                s.Warehouse.Name,
                s.QuantityOnHand,
                s.QuantityReserved,
                s.QuantityAvailable,
                s.ReorderPoint,
                s.AllowNegativeStock))
            .FirstOrDefaultAsync(cancellationToken);

        if (stockItem is null)
        {
            return Error.NotFound("Stock.ItemNotFound", "Stock item for the specified variant and warehouse was not found.");
        }

        return Result<StockItemDto>.Success(stockItem);
    }

    public async Task<Result<StockItemDto>> ReceiveStockAsync(Guid productVariantId, Guid? warehouseId, StockReceiveRequestDto request, CancellationToken cancellationToken = default)
    {
        var targetWarehouse = await ResolveWarehouseAsync(warehouseId, cancellationToken);
        if (targetWarehouse is null)
        {
            return Error.NotFound("Warehouse.NotFound", "No warehouse found to receive stock.");
        }

        var variant = await _context.ProductVariants.FirstOrDefaultAsync(v => v.Id == productVariantId, cancellationToken);
        if (variant is null)
        {
            return Error.NotFound("Stock.VariantNotFound", $"Variant with id '{productVariantId}' was not found.");
        }

        var stockItem = await _context.StockItems
            .FirstOrDefaultAsync(s => s.ProductVariantId == productVariantId && s.WarehouseId == targetWarehouse.Id, cancellationToken);

        if (stockItem is null)
        {
            stockItem = StockItem.Create(productVariantId, targetWarehouse.Id, variant.Sku, initialQuantityOnHand: 0);
            _context.StockItems.Add(stockItem);
        }

        stockItem.ReceiveStock(request.Quantity);

        // Record in ledger
        var ledgerEntry = StockLedgerEntry.Create(
            stockItemId: stockItem.Id,
            warehouseId: targetWarehouse.Id,
            productVariantId: productVariantId,
            sku: variant.Sku,
            entryType: StockLedgerEntryType.PurchaseReceipt,
            quantityChange: request.Quantity,
            quantityOnHandAfter: stockItem.QuantityOnHand,
            quantityReservedAfter: stockItem.QuantityReserved,
            referenceType: "Purchase",
            referenceId: null,
            reason: request.Reason,
            userId: _currentUserService.UserId?.ToString());

        _context.StockLedgerEntries.Add(ledgerEntry);
        await _context.SaveChangesAsync(cancellationToken);

        return await GetStockItemAsync(productVariantId, targetWarehouse.Id, cancellationToken);
    }

    public async Task<Result<StockItemDto>> AdjustStockAsync(Guid stockItemId, StockAdjustmentRequestDto request, CancellationToken cancellationToken = default)
    {
        var stockItem = await _context.StockItems
            .Include(s => s.Warehouse)
            .FirstOrDefaultAsync(s => s.Id == stockItemId, cancellationToken);

        if (stockItem is null)
        {
            return Error.NotFound("Stock.ItemNotFound", $"Stock item with id '{stockItemId}' was not found.");
        }

        int targetQuantity;
        if (request.QuantityDelta.HasValue)
        {
            targetQuantity = stockItem.QuantityOnHand + request.QuantityDelta.Value;
        }
        else if (request.NewQuantityOnHand.HasValue)
        {
            targetQuantity = request.NewQuantityOnHand.Value;
        }
        else
        {
            return Error.Validation("Stock.InvalidAdjustment", "Either new quantity on hand or quantity delta must be provided.");
        }

        var allowNegative = request.AllowNegative || stockItem.AllowNegativeStock;
        if (!allowNegative && targetQuantity < 0)
        {
            return Error.Validation("Stock.Insufficient", "Quantity on hand cannot be less than zero.");
        }

        var quantityDiff = targetQuantity - stockItem.QuantityOnHand;

        stockItem.AdjustQuantity(targetQuantity);

        // Record in ledger
        var ledgerEntry = StockLedgerEntry.Create(
            stockItemId: stockItem.Id,
            warehouseId: stockItem.WarehouseId,
            productVariantId: stockItem.ProductVariantId,
            sku: stockItem.Sku,
            entryType: StockLedgerEntryType.PhysicalAdjustment,
            quantityChange: quantityDiff,
            quantityOnHandAfter: stockItem.QuantityOnHand,
            quantityReservedAfter: stockItem.QuantityReserved,
            referenceType: "ManualAdjustment",
            referenceId: null,
            reason: string.IsNullOrWhiteSpace(request.Reason) ? "Manual stock adjustment" : request.Reason,
            userId: _currentUserService.UserId?.ToString());

        _context.StockLedgerEntries.Add(ledgerEntry);
        await _context.SaveChangesAsync(cancellationToken);

        return await GetStockItemAsync(stockItem.ProductVariantId, stockItem.WarehouseId, cancellationToken);
    }
    #endregion

    #region Concurrency-Safe Reservations
    public async Task<Result<StockReservationDto>> ReserveStockAsync(StockReservationRequestDto request, CancellationToken cancellationToken = default)
    {
        var variantLock = _variantLocks.GetOrAdd(request.ProductVariantId, _ => new SemaphoreSlim(1, 1));
        await variantLock.WaitAsync(cancellationToken);

        try
        {
            const int maxRetries = 3;
            for (var attempt = 1; attempt <= maxRetries; attempt++)
            {
                try
                {
                    var targetWarehouse = await ResolveWarehouseAsync(request.WarehouseId, cancellationToken);
                    if (targetWarehouse is null)
                    {
                        return Error.NotFound("Warehouse.NotFound", "No available warehouse found for reservation.");
                    }

                    var stockItem = await _context.StockItems
                        .FirstOrDefaultAsync(s => s.ProductVariantId == request.ProductVariantId && s.WarehouseId == targetWarehouse.Id, cancellationToken);

                    if (stockItem is null)
                    {
                        return Error.Validation("Stock.Unavailable", $"No stock available for variant '{request.ProductVariantId}'.");
                    }

                    // Invariant check: Prevent overselling
                    if (!stockItem.AllowNegativeStock && stockItem.QuantityAvailable < request.Quantity)
                    {
                        return Error.Validation(
                            "Stock.Insufficient",
                            $"Insufficient available stock. Available: {stockItem.QuantityAvailable}, Requested: {request.Quantity}.");
                    }

                    stockItem.Reserve(request.Quantity);

                    var now = _dateTimeProvider.UtcNow;
                    var expiresAt = now.AddMinutes(request.ExpiryMinutes);
                    var referenceId = string.IsNullOrWhiteSpace(request.ReferenceId) ? Guid.NewGuid().ToString("N") : request.ReferenceId;

                    var reservation = StockReservation.Create(
                        stockItemId: stockItem.Id,
                        productVariantId: request.ProductVariantId,
                        warehouseId: targetWarehouse.Id,
                        quantity: request.Quantity,
                        referenceType: request.ReferenceType,
                        referenceId: referenceId,
                        expiresAtUtc: expiresAt);

                    _context.StockReservations.Add(reservation);

                    // Record in ledger
                    var ledgerEntry = StockLedgerEntry.Create(
                        stockItemId: stockItem.Id,
                        warehouseId: targetWarehouse.Id,
                        productVariantId: request.ProductVariantId,
                        sku: stockItem.Sku,
                        entryType: StockLedgerEntryType.ReservationPlaced,
                        quantityChange: 0,
                        quantityOnHandAfter: stockItem.QuantityOnHand,
                        quantityReservedAfter: stockItem.QuantityReserved,
                        referenceType: request.ReferenceType,
                        referenceId: referenceId,
                        reason: $"Reservation for {request.ReferenceType} #{referenceId}",
                        userId: _currentUserService.UserId?.ToString());

                    _context.StockLedgerEntries.Add(ledgerEntry);
                    await _context.SaveChangesAsync(cancellationToken);

                    var dto = new StockReservationDto(
                        reservation.Id,
                        reservation.ProductVariantId,
                        reservation.WarehouseId,
                        reservation.Quantity,
                        reservation.ReferenceType,
                        reservation.ReferenceId,
                        reservation.ExpiresAtUtc,
                        reservation.Status);

                    return Result<StockReservationDto>.Success(dto);
                }
                catch (DbUpdateConcurrencyException) when (attempt < maxRetries)
                {
                    _context.ChangeTracker.Clear();
                    await Task.Delay(20 * attempt, cancellationToken);
                }
                catch (DbUpdateConcurrencyException)
                {
                    return Error.Conflict("Stock.ConcurrencyConflict", "Failed to reserve stock due to high concurrent demand. Please try again.");
                }
            }

            return Error.Conflict("Stock.ConcurrencyConflict", "Failed to complete reservation due to concurrency.");
        }
        finally
        {
            variantLock.Release();
        }
    }

    public async Task<Result> CommitReservationAsync(Guid reservationId, CancellationToken cancellationToken = default)
    {
        const int maxRetries = 3;
        for (var attempt = 1; attempt <= maxRetries; attempt++)
        {
            try
            {
                var reservation = await _context.StockReservations.FirstOrDefaultAsync(r => r.Id == reservationId, cancellationToken);
                if (reservation is null)
                {
                    return Error.NotFound("Reservation.NotFound", $"Reservation with id '{reservationId}' was not found.");
                }

                if (reservation.Status != StockReservationStatus.Active)
                {
                    // Already committed or released
                    return Result.Success();
                }

                var stockItem = await _context.StockItems.FirstOrDefaultAsync(s => s.Id == reservation.StockItemId, cancellationToken);
                if (stockItem is null)
                {
                    return Error.NotFound("Stock.ItemNotFound", "Associated stock item was not found.");
                }

                reservation.Commit();
                stockItem.CommitReservation(reservation.Quantity);

                var ledgerEntry = StockLedgerEntry.Create(
                    stockItemId: stockItem.Id,
                    warehouseId: stockItem.WarehouseId,
                    productVariantId: stockItem.ProductVariantId,
                    sku: stockItem.Sku,
                    entryType: StockLedgerEntryType.ReservationCommitted,
                    quantityChange: -reservation.Quantity,
                    quantityOnHandAfter: stockItem.QuantityOnHand,
                    quantityReservedAfter: stockItem.QuantityReserved,
                    referenceType: reservation.ReferenceType,
                    referenceId: reservation.ReferenceId,
                    reason: $"Committed reservation #{reservation.Id}",
                    userId: _currentUserService.UserId?.ToString());

                _context.StockLedgerEntries.Add(ledgerEntry);
                await _context.SaveChangesAsync(cancellationToken);

                return Result.Success();
            }
            catch (DbUpdateConcurrencyException) when (attempt < maxRetries)
            {
                _context.ChangeTracker.Clear();
                await Task.Delay(20 * attempt, cancellationToken);
            }
            catch (DbUpdateConcurrencyException)
            {
                return Error.Conflict("Stock.ConcurrencyConflict", "Failed to commit reservation due to high concurrent demand.");
            }
        }

        return Result.Success();
    }

    public async Task<Result> ReleaseReservationAsync(Guid reservationId, CancellationToken cancellationToken = default)
    {
        const int maxRetries = 3;
        for (var attempt = 1; attempt <= maxRetries; attempt++)
        {
            try
            {
                var reservation = await _context.StockReservations.FirstOrDefaultAsync(r => r.Id == reservationId, cancellationToken);
                if (reservation is null)
                {
                    return Error.NotFound("Reservation.NotFound", $"Reservation with id '{reservationId}' was not found.");
                }

                if (reservation.Status != StockReservationStatus.Active)
                {
                    // Already released, committed, or expired
                    return Result.Success();
                }

                var stockItem = await _context.StockItems.FirstOrDefaultAsync(s => s.Id == reservation.StockItemId, cancellationToken);
                if (stockItem is null)
                {
                    return Error.NotFound("Stock.ItemNotFound", "Associated stock item was not found.");
                }

                reservation.Release();
                stockItem.ReleaseReservation(reservation.Quantity);

                var ledgerEntry = StockLedgerEntry.Create(
                    stockItemId: stockItem.Id,
                    warehouseId: stockItem.WarehouseId,
                    productVariantId: stockItem.ProductVariantId,
                    sku: stockItem.Sku,
                    entryType: StockLedgerEntryType.ReservationReleased,
                    quantityChange: 0,
                    quantityOnHandAfter: stockItem.QuantityOnHand,
                    quantityReservedAfter: stockItem.QuantityReserved,
                    referenceType: reservation.ReferenceType,
                    referenceId: reservation.ReferenceId,
                    reason: $"Released reservation #{reservation.Id}",
                    userId: _currentUserService.UserId?.ToString());

                _context.StockLedgerEntries.Add(ledgerEntry);
                await _context.SaveChangesAsync(cancellationToken);

                return Result.Success();
            }
            catch (DbUpdateConcurrencyException) when (attempt < maxRetries)
            {
                _context.ChangeTracker.Clear();
                await Task.Delay(20 * attempt, cancellationToken);
            }
            catch (DbUpdateConcurrencyException)
            {
                return Error.Conflict("Stock.ConcurrencyConflict", "Failed to release reservation due to high concurrent demand.");
            }
        }

        return Result.Success();
    }

    public async Task<Result<int>> ReleaseExpiredReservationsAsync(CancellationToken cancellationToken = default)
    {
        var now = _dateTimeProvider.UtcNow;
        var expiredReservations = await _context.StockReservations
            .Where(r => r.Status == StockReservationStatus.Active && r.ExpiresAtUtc <= now)
            .ToListAsync(cancellationToken);

        if (expiredReservations.Count == 0)
        {
            return Result<int>.Success(0);
        }

        foreach (var reservation in expiredReservations)
        {
            var stockItem = await _context.StockItems.FirstOrDefaultAsync(s => s.Id == reservation.StockItemId, cancellationToken);
            if (stockItem is not null)
            {
                reservation.Expire();
                stockItem.ReleaseReservation(reservation.Quantity);

                var ledgerEntry = StockLedgerEntry.Create(
                    stockItemId: stockItem.Id,
                    warehouseId: stockItem.WarehouseId,
                    productVariantId: stockItem.ProductVariantId,
                    sku: stockItem.Sku,
                    entryType: StockLedgerEntryType.ReservationReleased,
                    quantityChange: 0,
                    quantityOnHandAfter: stockItem.QuantityOnHand,
                    quantityReservedAfter: stockItem.QuantityReserved,
                    referenceType: reservation.ReferenceType,
                    referenceId: reservation.ReferenceId,
                    reason: $"Expired reservation #{reservation.Id} automatically released",
                    userId: "SYSTEM");

                _context.StockLedgerEntries.Add(ledgerEntry);
            }
        }

        await _context.SaveChangesAsync(cancellationToken);
        return Result<int>.Success(expiredReservations.Count);
    }
    #endregion

    #region Stock Movements
    public async Task<Result<StockMovementDto>> CreateStockMovementAsync(StockMovementRequestDto request, CancellationToken cancellationToken = default)
    {
        var sourceWh = await _context.Warehouses.FirstOrDefaultAsync(w => w.Id == request.SourceWarehouseId, cancellationToken);
        var destWh = await _context.Warehouses.FirstOrDefaultAsync(w => w.Id == request.DestinationWarehouseId, cancellationToken);

        if (sourceWh is null || destWh is null)
        {
            return Error.NotFound("Warehouse.NotFound", "Source or destination warehouse was not found.");
        }

        var sourceStockItem = await _context.StockItems
            .FirstOrDefaultAsync(s => s.ProductVariantId == request.ProductVariantId && s.WarehouseId == request.SourceWarehouseId, cancellationToken);

        if (sourceStockItem is null || (!sourceStockItem.AllowNegativeStock && sourceStockItem.QuantityAvailable < request.Quantity))
        {
            return Error.Validation("Stock.Insufficient", "Insufficient available stock in source warehouse to transfer.");
        }

        sourceStockItem.DispatchStock(request.Quantity);

        var movement = StockMovement.Create(
            request.ProductVariantId,
            request.SourceWarehouseId,
            request.DestinationWarehouseId,
            request.Quantity,
            request.ReferenceNumber,
            request.Notes);

        _context.StockMovements.Add(movement);

        // Record source ledger entry
        var sourceLedger = StockLedgerEntry.Create(
            stockItemId: sourceStockItem.Id,
            warehouseId: sourceWh.Id,
            productVariantId: request.ProductVariantId,
            sku: sourceStockItem.Sku,
            entryType: StockLedgerEntryType.MovementTransferOut,
            quantityChange: -request.Quantity,
            quantityOnHandAfter: sourceStockItem.QuantityOnHand,
            quantityReservedAfter: sourceStockItem.QuantityReserved,
            referenceType: "StockMovement",
            referenceId: request.ReferenceNumber,
            reason: $"Transfer to {destWh.Name} (#{request.ReferenceNumber})",
            userId: _currentUserService.UserId?.ToString());

        _context.StockLedgerEntries.Add(sourceLedger);
        await _context.SaveChangesAsync(cancellationToken);

        var dto = new StockMovementDto(
            movement.Id,
            movement.ProductVariantId,
            movement.SourceWarehouseId,
            movement.DestinationWarehouseId,
            movement.Quantity,
            movement.Status,
            movement.ReferenceNumber,
            movement.Notes,
            movement.CreatedAtUtc);

        return Result<StockMovementDto>.Success(dto);
    }

    public async Task<Result<StockMovementDto>> CompleteStockMovementAsync(Guid movementId, CancellationToken cancellationToken = default)
    {
        var movement = await _context.StockMovements.FirstOrDefaultAsync(m => m.Id == movementId, cancellationToken);
        if (movement is null)
        {
            return Error.NotFound("Movement.NotFound", $"Stock movement with id '{movementId}' was not found.");
        }

        if (movement.Status != StockMovementStatus.Pending)
        {
            return Error.Validation("Movement.InvalidState", $"Movement status '{movement.Status}' cannot be completed.");
        }

        var variant = await _context.ProductVariants.FirstOrDefaultAsync(v => v.Id == movement.ProductVariantId, cancellationToken);
        if (variant is null)
        {
            return Error.NotFound("Stock.VariantNotFound", "Associated product variant was not found.");
        }

        var destStockItem = await _context.StockItems
            .FirstOrDefaultAsync(s => s.ProductVariantId == movement.ProductVariantId && s.WarehouseId == movement.DestinationWarehouseId, cancellationToken);

        if (destStockItem is null)
        {
            destStockItem = StockItem.Create(movement.ProductVariantId, movement.DestinationWarehouseId, variant.Sku, initialQuantityOnHand: 0);
            _context.StockItems.Add(destStockItem);
        }

        destStockItem.ReceiveStock(movement.Quantity);
        movement.Complete();

        // Record destination ledger entry
        var destLedger = StockLedgerEntry.Create(
            stockItemId: destStockItem.Id,
            warehouseId: movement.DestinationWarehouseId,
            productVariantId: movement.ProductVariantId,
            sku: destStockItem.Sku,
            entryType: StockLedgerEntryType.MovementTransferIn,
            quantityChange: movement.Quantity,
            quantityOnHandAfter: destStockItem.QuantityOnHand,
            quantityReservedAfter: destStockItem.QuantityReserved,
            referenceType: "StockMovement",
            referenceId: movement.ReferenceNumber,
            reason: $"Completed transfer from source warehouse (#{movement.ReferenceNumber})",
            userId: _currentUserService.UserId?.ToString());

        _context.StockLedgerEntries.Add(destLedger);
        await _context.SaveChangesAsync(cancellationToken);

        var dto = new StockMovementDto(
            movement.Id,
            movement.ProductVariantId,
            movement.SourceWarehouseId,
            movement.DestinationWarehouseId,
            movement.Quantity,
            movement.Status,
            movement.ReferenceNumber,
            movement.Notes,
            movement.CreatedAtUtc);

        return Result<StockMovementDto>.Success(dto);
    }
    #endregion

    #region Audit Ledger
    public async Task<Result<PagedList<StockLedgerEntryDto>>> GetLedgerEntriesAsync(
        Guid? productVariantId = null,
        Guid? warehouseId = null,
        int pageNumber = 1,
        int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        var query = _context.StockLedgerEntries.AsNoTracking();

        if (productVariantId.HasValue)
        {
            query = query.Where(l => l.ProductVariantId == productVariantId.Value);
        }

        if (warehouseId.HasValue)
        {
            query = query.Where(l => l.WarehouseId == warehouseId.Value);
        }

        query = query.OrderByDescending(l => l.CreatedAtUtc);

        var totalCount = await query.CountAsync(cancellationToken);
        pageNumber = Math.Max(1, pageNumber);
        pageSize = Math.Clamp(pageSize, 1, 200);

        var items = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(l => new StockLedgerEntryDto(
                l.Id,
                l.StockItemId,
                l.WarehouseId,
                l.ProductVariantId,
                l.Sku,
                l.EntryType,
                l.QuantityChange,
                l.QuantityOnHandAfter,
                l.QuantityReservedAfter,
                l.QuantityAvailableAfter,
                l.ReferenceType,
                l.ReferenceId,
                l.Reason,
                l.UserId,
                l.CreatedAtUtc))
            .ToListAsync(cancellationToken);

        return Result<PagedList<StockLedgerEntryDto>>.Success(new PagedList<StockLedgerEntryDto>(items, totalCount, pageNumber, pageSize));
    }
    #endregion

    #region Helper Methods
    private async Task<Warehouse?> ResolveWarehouseAsync(Guid? warehouseId, CancellationToken cancellationToken)
    {
        if (warehouseId.HasValue)
        {
            var wh = await _context.Warehouses.FirstOrDefaultAsync(w => w.Id == warehouseId.Value && w.IsActive && !w.IsDeleted, cancellationToken);
            if (wh is not null) return wh;
        }

        // 1. Default active warehouse
        var defaultWh = await _context.Warehouses.FirstOrDefaultAsync(w => w.IsDefault && w.IsActive && !w.IsDeleted, cancellationToken);
        if (defaultWh is not null) return defaultWh;

        // 2. Any active warehouse
        var activeWh = await _context.Warehouses.FirstOrDefaultAsync(w => w.IsActive && !w.IsDeleted, cancellationToken);
        if (activeWh is not null) return activeWh;

        // 3. Central warehouse by code if exists
        var centralWh = await _context.Warehouses.FirstOrDefaultAsync(w => w.Code == "WH-CENTRAL-01" && !w.IsDeleted, cancellationToken);
        if (centralWh is not null)
        {
            if (!centralWh.IsActive || !centralWh.IsDefault)
            {
                centralWh.Update(centralWh.Code, centralWh.Name, centralWh.Address, isDefault: true, isActive: true);
                await _context.SaveChangesAsync(cancellationToken);
            }
            return centralWh;
        }

        // 4. Auto-seed initial central warehouse idempotently if none exists
        var initialWh = Warehouse.Create("WH-CENTRAL-01", "انبار مرکزی سوپرمارکت تازهچین", "تهران، میدان آزادی، بلوار شهید لشگری، مجتمع ترابری تازهچین", isDefault: true);
        _context.Warehouses.Add(initialWh);
        await _context.SaveChangesAsync(cancellationToken);
        return initialWh;
    }
    #endregion
}

using Microsoft.EntityFrameworkCore;
using Shop.Application.Common;
using Shop.Application.Modules.Orders;
using Shop.Application.Modules.Shipping;
using Shop.Domain.Modules.Orders;
using Shop.Domain.Modules.Shipping;
using Shop.Infrastructure.Persistence;

namespace Shop.Infrastructure.Services;

public class ShippingService : IShippingService
{
    private readonly ShopDbContext _context;

    public ShippingService(ShopDbContext context)
    {
        _context = context;
    }

    #region Shipping Methods
    public async Task<Result<IReadOnlyList<ShippingMethodDto>>> GetShippingMethodsAsync(bool includeInactive = false, CancellationToken cancellationToken = default)
    {
        var query = _context.ShippingMethods.AsNoTracking();
        if (!includeInactive)
        {
            query = query.Where(s => s.IsActive);
        }

        var methods = await query
            .OrderBy(s => s.Cost)
            .Select(s => new ShippingMethodDto(
                s.Id,
                s.Name,
                s.Description,
                s.Cost,
                s.EstimatedDays,
                s.FreeAboveSubtotal,
                s.IsActive))
            .ToListAsync(cancellationToken);

        return Result.Success<IReadOnlyList<ShippingMethodDto>>(methods);
    }

    public async Task<Result<ShippingMethodDto>> GetShippingMethodByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var method = await _context.ShippingMethods
            .AsNoTracking()
            .Where(s => s.Id == id)
            .Select(s => new ShippingMethodDto(
                s.Id,
                s.Name,
                s.Description,
                s.Cost,
                s.EstimatedDays,
                s.FreeAboveSubtotal,
                s.IsActive))
            .FirstOrDefaultAsync(cancellationToken);

        if (method is null)
        {
            return Error.NotFound("ShippingMethod.NotFound", $"Shipping method with id '{id}' was not found.");
        }

        return Result<ShippingMethodDto>.Success(method);
    }

    public async Task<Result<ShippingMethodDto>> CreateShippingMethodAsync(CreateShippingMethodRequestDto request, CancellationToken cancellationToken = default)
    {
        var method = ShippingMethod.Create(
            request.Name,
            request.Cost,
            request.Description,
            request.EstimatedDays,
            request.FreeAboveSubtotal);

        _context.ShippingMethods.Add(method);
        await _context.SaveChangesAsync(cancellationToken);

        return await GetShippingMethodByIdAsync(method.Id, cancellationToken);
    }

    public async Task<Result<ShippingMethodDto>> UpdateShippingMethodAsync(Guid id, UpdateShippingMethodRequestDto request, CancellationToken cancellationToken = default)
    {
        var method = await _context.ShippingMethods.FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
        if (method is null)
        {
            return Error.NotFound("ShippingMethod.NotFound", $"Shipping method with id '{id}' was not found.");
        }

        method.Update(
            request.Name,
            request.Cost,
            request.Description,
            request.EstimatedDays,
            request.FreeAboveSubtotal,
            request.IsActive);

        await _context.SaveChangesAsync(cancellationToken);
        return await GetShippingMethodByIdAsync(method.Id, cancellationToken);
    }

    public async Task<Result> DeleteShippingMethodAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var method = await _context.ShippingMethods.FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
        if (method is null)
        {
            return Error.NotFound("ShippingMethod.NotFound", $"Shipping method with id '{id}' was not found.");
        }

        _context.ShippingMethods.Remove(method);
        await _context.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
    #endregion

    #region Calculation (Fixed, Zone & Rule-Based)
    public Task<Result<decimal>> CalculateShippingFeeAsync(Guid shippingMethodId, decimal subtotal, CancellationToken cancellationToken = default)
    {
        return CalculateShippingFeeAsync(shippingMethodId, address: null, subtotal, totalWeightKg: 0m, cancellationToken);
    }

    public async Task<Result<decimal>> CalculateShippingFeeAsync(
        Guid shippingMethodId,
        AddressDto? address,
        decimal subtotal,
        decimal totalWeightKg = 0m,
        CancellationToken cancellationToken = default)
    {
        var method = await _context.ShippingMethods.FirstOrDefaultAsync(s => s.Id == shippingMethodId && s.IsActive, cancellationToken);
        if (method is null)
        {
            return Error.NotFound("ShippingMethod.NotFound", $"Shipping method with id '{shippingMethodId}' was not found or is inactive.");
        }

        // 1. If address provided, find matching zones ordered by specificity (most specific first)
        var matchedZones = new List<ShippingZone>();
        if (address is not null)
        {
            var activeZones = await _context.ShippingZones
                .AsNoTracking()
                .Where(z => z.IsActive)
                .ToListAsync(cancellationToken);

            matchedZones = activeZones
                .Where(z => z.IsMatch(address.Country, address.StateOrProvince, address.City, address.PostalCode))
                .OrderByDescending(z => z.GetSpecificityScore())
                .ToList();
        }

        // 2. Look for applicable shipping rate for this method and most specific matched zone (or global)
        var rates = await _context.ShippingRates
            .AsNoTracking()
            .Where(r => r.ShippingMethodId == shippingMethodId && r.IsActive)
            .ToListAsync(cancellationToken);

        ShippingRate? applicableRate = null;
        foreach (var zone in matchedZones)
        {
            applicableRate = rates.FirstOrDefault(r => r.ShippingZoneId == zone.Id && r.AppliesTo(subtotal, totalWeightKg));
            if (applicableRate is not null)
            {
                break;
            }
        }

        applicableRate ??= rates.FirstOrDefault(r => r.ShippingZoneId == null && r.AppliesTo(subtotal, totalWeightKg));

        if (applicableRate is not null)
        {
            var fee = applicableRate.CalculateFee(subtotal, totalWeightKg);
            return Result.Success(fee);
        }

        // 3. Fallback to base shipping method calculation
        var defaultFee = method.CalculateShippingFee(subtotal);
        return Result.Success(defaultFee);
    }

    public async Task<Result<bool>> ValidateAddressForShippingAsync(AddressDto address, Guid? shippingMethodId = null, CancellationToken cancellationToken = default)
    {
        if (address is null)
        {
            return Error.Validation("Shipping.AddressRequired", "Shipping address is required for validation.");
        }

        var activeZones = await _context.ShippingZones
            .AsNoTracking()
            .Where(z => z.IsActive)
            .ToListAsync(cancellationToken);

        // If no shipping zones are configured, allow shipping to any address (open shipping)
        if (activeZones.Count == 0)
        {
            return Result.Success(true);
        }

        var matchedZone = activeZones.FirstOrDefault(z => z.IsMatch(address.Country, address.StateOrProvince, address.City, address.PostalCode));

        if (matchedZone is null)
        {
            return Result.Success(false);
        }

        // If a specific shipping method is provided, check if it has rates for this zone
        if (shippingMethodId.HasValue)
        {
            var hasRate = await _context.ShippingRates
                .AsNoTracking()
                .AnyAsync(r => r.ShippingMethodId == shippingMethodId.Value && r.IsActive && 
                    (r.ShippingZoneId == matchedZone.Id || r.ShippingZoneId == null), cancellationToken);

            return Result.Success(hasRate);
        }

        // Check if ANY active shipping method has rates for this zone
        var anyMethodHasRate = await _context.ShippingRates
            .AsNoTracking()
            .Where(r => r.IsActive && (r.ShippingZoneId == matchedZone.Id || r.ShippingZoneId == null))
            .Select(r => r.ShippingMethodId)
            .Distinct()
            .AnyAsync(cancellationToken);

        return Result.Success(anyMethodHasRate);
    }
    #endregion

    #region Shipping Zones
    public async Task<Result<IReadOnlyList<ShippingZoneDto>>> GetShippingZonesAsync(bool includeInactive = false, CancellationToken cancellationToken = default)
    {
        var query = _context.ShippingZones.AsNoTracking();
        if (!includeInactive) query = query.Where(z => z.IsActive);

        var zones = await query
            .OrderBy(z => z.Name)
            .Select(z => new ShippingZoneDto(
                z.Id,
                z.Name,
                z.Country,
                z.StateOrProvince,
                z.City,
                z.PostalCodePattern,
                z.IsActive))
            .ToListAsync(cancellationToken);

        return Result.Success<IReadOnlyList<ShippingZoneDto>>(zones);
    }

    public async Task<Result<ShippingZoneDto>> GetShippingZoneByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var zone = await _context.ShippingZones
            .AsNoTracking()
            .Where(z => z.Id == id)
            .Select(z => new ShippingZoneDto(
                z.Id,
                z.Name,
                z.Country,
                z.StateOrProvince,
                z.City,
                z.PostalCodePattern,
                z.IsActive))
            .FirstOrDefaultAsync(cancellationToken);

        if (zone is null)
        {
            return Error.NotFound("ShippingZone.NotFound", $"Shipping zone with id '{id}' was not found.");
        }

        return Result.Success(zone);
    }

    public async Task<Result<ShippingZoneDto>> CreateShippingZoneAsync(CreateShippingZoneRequestDto request, CancellationToken cancellationToken = default)
    {
        var zone = ShippingZone.Create(
            request.Name,
            request.Country,
            request.StateOrProvince,
            request.City,
            request.PostalCodePattern,
            request.IsActive);

        _context.ShippingZones.Add(zone);
        await _context.SaveChangesAsync(cancellationToken);

        return await GetShippingZoneByIdAsync(zone.Id, cancellationToken);
    }

    public async Task<Result<ShippingZoneDto>> UpdateShippingZoneAsync(Guid id, UpdateShippingZoneRequestDto request, CancellationToken cancellationToken = default)
    {
        var zone = await _context.ShippingZones.FirstOrDefaultAsync(z => z.Id == id, cancellationToken);
        if (zone is null)
        {
            return Error.NotFound("ShippingZone.NotFound", $"Shipping zone with id '{id}' was not found.");
        }

        zone.Update(
            request.Name,
            request.Country,
            request.StateOrProvince,
            request.City,
            request.PostalCodePattern,
            request.IsActive);

        await _context.SaveChangesAsync(cancellationToken);
        return await GetShippingZoneByIdAsync(zone.Id, cancellationToken);
    }

    public async Task<Result> DeleteShippingZoneAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var zone = await _context.ShippingZones.FirstOrDefaultAsync(z => z.Id == id, cancellationToken);
        if (zone is null)
        {
            return Error.NotFound("ShippingZone.NotFound", $"Shipping zone with id '{id}' was not found.");
        }

        _context.ShippingZones.Remove(zone);
        await _context.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
    #endregion

    #region Shipping Rates
    public async Task<Result<IReadOnlyList<ShippingRateDto>>> GetShippingRatesAsync(Guid? shippingMethodId = null, bool includeInactive = false, CancellationToken cancellationToken = default)
    {
        var query = _context.ShippingRates
            .Include(r => r.ShippingZone)
            .AsNoTracking();

        if (shippingMethodId.HasValue)
        {
            query = query.Where(r => r.ShippingMethodId == shippingMethodId.Value);
        }

        if (!includeInactive)
        {
            query = query.Where(r => r.IsActive);
        }

        var rates = await query
            .OrderBy(r => r.BaseRate)
            .Select(r => new ShippingRateDto(
                r.Id,
                r.ShippingMethodId,
                r.ShippingZoneId,
                r.ShippingZone != null ? r.ShippingZone.Name : null,
                r.RateName,
                r.BaseRate,
                r.PerKgRate,
                r.MinWeightKg,
                r.MaxWeightKg,
                r.MinSubtotal,
                r.FreeAboveSubtotal,
                r.IsActive))
            .ToListAsync(cancellationToken);

        return Result.Success<IReadOnlyList<ShippingRateDto>>(rates);
    }

    public async Task<Result<ShippingRateDto>> GetShippingRateByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var rate = await _context.ShippingRates
            .Include(r => r.ShippingZone)
            .AsNoTracking()
            .Where(r => r.Id == id)
            .Select(r => new ShippingRateDto(
                r.Id,
                r.ShippingMethodId,
                r.ShippingZoneId,
                r.ShippingZone != null ? r.ShippingZone.Name : null,
                r.RateName,
                r.BaseRate,
                r.PerKgRate,
                r.MinWeightKg,
                r.MaxWeightKg,
                r.MinSubtotal,
                r.FreeAboveSubtotal,
                r.IsActive))
            .FirstOrDefaultAsync(cancellationToken);

        if (rate is null)
        {
            return Error.NotFound("ShippingRate.NotFound", $"Shipping rate with id '{id}' was not found.");
        }

        return Result.Success(rate);
    }

    public async Task<Result<ShippingRateDto>> CreateShippingRateAsync(CreateShippingRateRequestDto request, CancellationToken cancellationToken = default)
    {
        var rate = ShippingRate.Create(
            request.ShippingMethodId,
            request.RateName,
            request.BaseRate,
            request.ShippingZoneId,
            request.PerKgRate,
            request.MinWeightKg,
            request.MaxWeightKg,
            request.MinSubtotal,
            request.FreeAboveSubtotal,
            request.IsActive);

        _context.ShippingRates.Add(rate);
        await _context.SaveChangesAsync(cancellationToken);

        return await GetShippingRateByIdAsync(rate.Id, cancellationToken);
    }

    public async Task<Result<ShippingRateDto>> UpdateShippingRateAsync(Guid id, UpdateShippingRateRequestDto request, CancellationToken cancellationToken = default)
    {
        var rate = await _context.ShippingRates.FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
        if (rate is null)
        {
            return Error.NotFound("ShippingRate.NotFound", $"Shipping rate with id '{id}' was not found.");
        }

        rate.Update(
            request.RateName,
            request.BaseRate,
            request.ShippingZoneId,
            request.PerKgRate,
            request.MinWeightKg,
            request.MaxWeightKg,
            request.MinSubtotal,
            request.FreeAboveSubtotal,
            request.IsActive);

        await _context.SaveChangesAsync(cancellationToken);
        return await GetShippingRateByIdAsync(rate.Id, cancellationToken);
    }

    public async Task<Result> DeleteShippingRateAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var rate = await _context.ShippingRates.FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
        if (rate is null)
        {
            return Error.NotFound("ShippingRate.NotFound", $"Shipping rate with id '{id}' was not found.");
        }

        _context.ShippingRates.Remove(rate);
        await _context.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
    #endregion

    #region Shipments & Fulfillment Tracking
    public async Task<Result<ShipmentDto>> CreateShipmentAsync(CreateShipmentRequestDto request, CancellationToken cancellationToken = default)
    {
        var order = await _context.Orders
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == request.OrderId, cancellationToken);

        if (order is null)
        {
            return Error.NotFound("Order.NotFound", $"Order '{request.OrderId}' was not found.");
        }

        var shipment = Shipment.Create(
            order.Id,
            order.OrderNumber,
            order.ShippingMethodId ?? Guid.Empty,
            order.ShippingMethodName,
            request.Carrier,
            request.TrackingNumber,
            request.TrackingUrl,
            request.EstimatedDeliveryDateUtc,
            request.Notes);

        if (request.Items != null && request.Items.Count > 0)
        {
            foreach (var item in request.Items)
            {
                shipment.AddItem(item.OrderItemId, item.ProductVariantId, item.Sku, item.ProductName, item.Quantity);
            }
        }
        else
        {
            // Default: attach all order items to shipment
            foreach (var item in order.Items)
            {
                shipment.AddItem(item.Id, item.ProductVariantId, item.VariantSku, item.ProductName, item.Quantity);
            }
        }

        _context.Shipments.Add(shipment);

        // Sync order status: If order is Paid or Processing, move to Shipped
        if (order.Status == OrderStatus.Paid || order.Status == OrderStatus.Processing)
        {
            order.MarkAsShipped(request.TrackingNumber, "ShipmentService");
            shipment.MarkAsInTransit();
        }

        await _context.SaveChangesAsync(cancellationToken);

        return await GetShipmentByIdAsync(shipment.Id, cancellationToken);
    }

    public async Task<Result<ShipmentDto>> UpdateShipmentStatusAsync(Guid shipmentId, UpdateShipmentStatusRequestDto request, CancellationToken cancellationToken = default)
    {
        var shipment = await _context.Shipments
            .Include(s => s.Items)
            .FirstOrDefaultAsync(s => s.Id == shipmentId, cancellationToken);

        if (shipment is null)
        {
            return Error.NotFound("Shipment.NotFound", $"Shipment with id '{shipmentId}' was not found.");
        }

        var order = await _context.Orders.FirstOrDefaultAsync(o => o.Id == shipment.OrderId, cancellationToken);

        switch (request.Status)
        {
            case ShippingStatus.ReadyForPickup:
                shipment.MarkAsReadyForPickup();
                break;
            case ShippingStatus.InTransit:
                shipment.MarkAsInTransit(request.Carrier, request.TrackingNumber, request.TrackingUrl);
                if (order != null && order.Status != OrderStatus.Delivered && order.Status != OrderStatus.Cancelled)
                {
                    order.MarkAsShipped(request.TrackingNumber ?? shipment.TrackingNumber, "ShipmentService");
                }
                break;
            case ShippingStatus.OutForDelivery:
                shipment.MarkAsOutForDelivery();
                break;
            case ShippingStatus.Delivered:
                shipment.MarkAsDelivered(request.Notes);
                if (order != null && order.Status != OrderStatus.Delivered && order.Status != OrderStatus.Cancelled)
                {
                    order.MarkAsDelivered(request.Notes, "ShipmentService");
                }
                break;
            case ShippingStatus.FailedDelivery:
                shipment.MarkAsFailedDelivery(request.Notes ?? "Delivery attempt failed");
                break;
            case ShippingStatus.Returned:
                shipment.MarkAsReturned(request.Notes ?? "Package returned to sender");
                break;
        }

        await _context.SaveChangesAsync(cancellationToken);

        return MapToShipmentDto(shipment);
    }

    public async Task<Result<IReadOnlyList<ShipmentDto>>> GetShipmentsByOrderIdAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        var shipments = await _context.Shipments
            .Include(s => s.Items)
            .AsNoTracking()
            .Where(s => s.OrderId == orderId)
            .OrderByDescending(s => s.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        return Result.Success<IReadOnlyList<ShipmentDto>>(shipments.Select(MapToShipmentDto).ToList());
    }

    public async Task<Result<ShipmentDto>> GetShipmentByIdAsync(Guid shipmentId, CancellationToken cancellationToken = default)
    {
        var shipment = await _context.Shipments
            .Include(s => s.Items)
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == shipmentId, cancellationToken);

        if (shipment is null)
        {
            return Error.NotFound("Shipment.NotFound", $"Shipment with id '{shipmentId}' was not found.");
        }

        return Result.Success(MapToShipmentDto(shipment));
    }

    private static ShipmentDto MapToShipmentDto(Shipment s)
    {
        return new ShipmentDto(
            s.Id,
            s.OrderId,
            s.OrderNumber,
            s.ShippingMethodId,
            s.ShippingMethodName,
            s.Carrier,
            s.TrackingNumber,
            s.TrackingUrl,
            s.Status,
            s.ShippedAtUtc,
            s.EstimatedDeliveryDateUtc,
            s.DeliveredAtUtc,
            s.Notes,
            s.CreatedAtUtc,
            s.Items.Select(i => new ShipmentItemDto(
                i.Id,
                i.OrderItemId,
                i.ProductVariantId,
                i.Sku,
                i.ProductName,
                i.Quantity)).ToList());
    }
    #endregion
}

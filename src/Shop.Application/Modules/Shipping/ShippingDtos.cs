using Shop.Application.Common;
using Shop.Application.Modules.Orders;
using Shop.Domain.Modules.Shipping;

namespace Shop.Application.Modules.Shipping;

// Shipping Method DTOs
public record ShippingMethodDto(
    Guid Id,
    string Name,
    string? Description,
    decimal Cost,
    int EstimatedDays,
    decimal? FreeAboveSubtotal,
    bool IsActive);

public record CreateShippingMethodRequestDto(
    string Name,
    decimal Cost,
    string? Description = null,
    int EstimatedDays = 3,
    decimal? FreeAboveSubtotal = null);

public record UpdateShippingMethodRequestDto(
    string Name,
    decimal Cost,
    string? Description,
    int EstimatedDays,
    decimal? FreeAboveSubtotal,
    bool IsActive);

// Shipping Zone DTOs
public record ShippingZoneDto(
    Guid Id,
    string Name,
    string? Country,
    string? StateOrProvince,
    string? City,
    string? PostalCodePattern,
    bool IsActive);

public record CreateShippingZoneRequestDto(
    string Name,
    string? Country = null,
    string? StateOrProvince = null,
    string? City = null,
    string? PostalCodePattern = null,
    bool IsActive = true);

public record UpdateShippingZoneRequestDto(
    string Name,
    string? Country,
    string? StateOrProvince,
    string? City,
    string? PostalCodePattern,
    bool IsActive);

// Shipping Rate DTOs
public record ShippingRateDto(
    Guid Id,
    Guid ShippingMethodId,
    Guid? ShippingZoneId,
    string? ShippingZoneName,
    string RateName,
    decimal BaseRate,
    decimal PerKgRate,
    decimal? MinWeightKg,
    decimal? MaxWeightKg,
    decimal? MinSubtotal,
    decimal? FreeAboveSubtotal,
    bool IsActive);

public record CreateShippingRateRequestDto(
    Guid ShippingMethodId,
    string RateName,
    decimal BaseRate,
    Guid? ShippingZoneId = null,
    decimal PerKgRate = 0m,
    decimal? MinWeightKg = null,
    decimal? MaxWeightKg = null,
    decimal? MinSubtotal = null,
    decimal? FreeAboveSubtotal = null,
    bool IsActive = true);

public record UpdateShippingRateRequestDto(
    string RateName,
    decimal BaseRate,
    Guid? ShippingZoneId,
    decimal PerKgRate,
    decimal? MinWeightKg,
    decimal? MaxWeightKg,
    decimal? MinSubtotal,
    decimal? FreeAboveSubtotal,
    bool IsActive);

// Shipment DTOs
public record ShipmentDto(
    Guid Id,
    Guid OrderId,
    string OrderNumber,
    Guid ShippingMethodId,
    string ShippingMethodName,
    string Carrier,
    string TrackingNumber,
    string? TrackingUrl,
    ShippingStatus Status,
    DateTime? ShippedAtUtc,
    DateTime? EstimatedDeliveryDateUtc,
    DateTime? DeliveredAtUtc,
    string? Notes,
    DateTime CreatedAtUtc,
    IReadOnlyList<ShipmentItemDto> Items);

public record ShipmentItemDto(
    Guid Id,
    Guid OrderItemId,
    Guid ProductVariantId,
    string Sku,
    string ProductName,
    int Quantity);

public record CreateShipmentRequestDto(
    Guid OrderId,
    string Carrier,
    string TrackingNumber,
    string? TrackingUrl = null,
    DateTime? EstimatedDeliveryDateUtc = null,
    string? Notes = null,
    IReadOnlyList<CreateShipmentItemRequestDto>? Items = null);

public record CreateShipmentItemRequestDto(
    Guid OrderItemId,
    Guid ProductVariantId,
    string Sku,
    string ProductName,
    int Quantity);

public record UpdateShipmentStatusRequestDto(
    ShippingStatus Status,
    string? Carrier = null,
    string? TrackingNumber = null,
    string? TrackingUrl = null,
    string? Notes = null);

public interface IShippingService
{
    // Methods
    Task<Result<IReadOnlyList<ShippingMethodDto>>> GetShippingMethodsAsync(bool includeInactive = false, CancellationToken cancellationToken = default);
    Task<Result<ShippingMethodDto>> GetShippingMethodByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Result<ShippingMethodDto>> CreateShippingMethodAsync(CreateShippingMethodRequestDto request, CancellationToken cancellationToken = default);
    Task<Result<ShippingMethodDto>> UpdateShippingMethodAsync(Guid id, UpdateShippingMethodRequestDto request, CancellationToken cancellationToken = default);
    Task<Result> DeleteShippingMethodAsync(Guid id, CancellationToken cancellationToken = default);

    // Fee calculation (fixed or zone/rule-based)
    Task<Result<decimal>> CalculateShippingFeeAsync(Guid shippingMethodId, decimal subtotal, CancellationToken cancellationToken = default);
    Task<Result<decimal>> CalculateShippingFeeAsync(Guid shippingMethodId, AddressDto? address, decimal subtotal, decimal totalWeightKg = 0m, CancellationToken cancellationToken = default);

    // Address validation for shipping zones
    Task<Result<bool>> ValidateAddressForShippingAsync(AddressDto address, Guid? shippingMethodId = null, CancellationToken cancellationToken = default);

    // Zones
    Task<Result<IReadOnlyList<ShippingZoneDto>>> GetShippingZonesAsync(bool includeInactive = false, CancellationToken cancellationToken = default);
    Task<Result<ShippingZoneDto>> GetShippingZoneByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Result<ShippingZoneDto>> CreateShippingZoneAsync(CreateShippingZoneRequestDto request, CancellationToken cancellationToken = default);
    Task<Result<ShippingZoneDto>> UpdateShippingZoneAsync(Guid id, UpdateShippingZoneRequestDto request, CancellationToken cancellationToken = default);
    Task<Result> DeleteShippingZoneAsync(Guid id, CancellationToken cancellationToken = default);

    // Rates
    Task<Result<IReadOnlyList<ShippingRateDto>>> GetShippingRatesAsync(Guid? shippingMethodId = null, bool includeInactive = false, CancellationToken cancellationToken = default);
    Task<Result<ShippingRateDto>> GetShippingRateByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Result<ShippingRateDto>> CreateShippingRateAsync(CreateShippingRateRequestDto request, CancellationToken cancellationToken = default);
    Task<Result<ShippingRateDto>> UpdateShippingRateAsync(Guid id, UpdateShippingRateRequestDto request, CancellationToken cancellationToken = default);
    Task<Result> DeleteShippingRateAsync(Guid id, CancellationToken cancellationToken = default);

    // Shipments & Tracking
    Task<Result<ShipmentDto>> CreateShipmentAsync(CreateShipmentRequestDto request, CancellationToken cancellationToken = default);
    Task<Result<ShipmentDto>> UpdateShipmentStatusAsync(Guid shipmentId, UpdateShipmentStatusRequestDto request, CancellationToken cancellationToken = default);
    Task<Result<IReadOnlyList<ShipmentDto>>> GetShipmentsByOrderIdAsync(Guid orderId, CancellationToken cancellationToken = default);
    Task<Result<ShipmentDto>> GetShipmentByIdAsync(Guid shipmentId, CancellationToken cancellationToken = default);
}

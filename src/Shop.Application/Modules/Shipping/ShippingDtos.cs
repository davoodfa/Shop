using Shop.Application.Common;

namespace Shop.Application.Modules.Shipping;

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

public interface IShippingService
{
    Task<Result<IReadOnlyList<ShippingMethodDto>>> GetShippingMethodsAsync(bool includeInactive = false, CancellationToken cancellationToken = default);
    Task<Result<ShippingMethodDto>> GetShippingMethodByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Result<ShippingMethodDto>> CreateShippingMethodAsync(CreateShippingMethodRequestDto request, CancellationToken cancellationToken = default);
    Task<Result<ShippingMethodDto>> UpdateShippingMethodAsync(Guid id, UpdateShippingMethodRequestDto request, CancellationToken cancellationToken = default);
    Task<Result> DeleteShippingMethodAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Result<decimal>> CalculateShippingFeeAsync(Guid shippingMethodId, decimal subtotal, CancellationToken cancellationToken = default);
}

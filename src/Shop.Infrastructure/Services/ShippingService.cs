using Microsoft.EntityFrameworkCore;
using Shop.Application.Common;
using Shop.Application.Modules.Shipping;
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

    public async Task<Result<decimal>> CalculateShippingFeeAsync(Guid shippingMethodId, decimal subtotal, CancellationToken cancellationToken = default)
    {
        var method = await _context.ShippingMethods.FirstOrDefaultAsync(s => s.Id == shippingMethodId, cancellationToken);
        if (method is null)
        {
            return Error.NotFound("ShippingMethod.NotFound", $"Shipping method with id '{shippingMethodId}' was not found.");
        }

        var fee = method.CalculateShippingFee(subtotal);
        return Result<decimal>.Success(fee);
    }
}

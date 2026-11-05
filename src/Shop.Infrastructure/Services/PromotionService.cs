using Microsoft.EntityFrameworkCore;
using Shop.Application.Common;
using Shop.Application.Modules.Promotions;
using Shop.Domain.Modules.Promotions;
using Shop.Infrastructure.Persistence;

namespace Shop.Infrastructure.Services;

public class PromotionService : IPromotionService
{
    private readonly ShopDbContext _context;
    private readonly IDateTimeProvider _dateTimeProvider;

    public PromotionService(ShopDbContext context, IDateTimeProvider dateTimeProvider)
    {
        _context = context;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<Result<IReadOnlyList<CouponDto>>> GetAllCouponsAsync(CancellationToken cancellationToken = default)
    {
        var coupons = await _context.Coupons
            .AsNoTracking()
            .OrderByDescending(c => c.CreatedAtUtc)
            .Select(c => new CouponDto(
                c.Id,
                c.Code,
                c.Description,
                c.DiscountType,
                c.DiscountValue,
                c.MinOrderAmount,
                c.MaxDiscountAmount,
                c.UsageLimit,
                c.TimesUsed,
                c.StartDateUtc,
                c.EndDateUtc,
                c.IsActive))
            .ToListAsync(cancellationToken);

        return Result.Success<IReadOnlyList<CouponDto>>(coupons);
    }

    public async Task<Result<CouponDto>> GetCouponByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var coupon = await _context.Coupons
            .AsNoTracking()
            .Where(c => c.Id == id)
            .Select(c => new CouponDto(
                c.Id,
                c.Code,
                c.Description,
                c.DiscountType,
                c.DiscountValue,
                c.MinOrderAmount,
                c.MaxDiscountAmount,
                c.UsageLimit,
                c.TimesUsed,
                c.StartDateUtc,
                c.EndDateUtc,
                c.IsActive))
            .FirstOrDefaultAsync(cancellationToken);

        if (coupon is null)
        {
            return Error.NotFound("Coupon.NotFound", $"Coupon with id '{id}' was not found.");
        }

        return Result<CouponDto>.Success(coupon);
    }

    public async Task<Result<CouponDto>> GetCouponByCodeAsync(string code, CancellationToken cancellationToken = default)
    {
        var normalizedCode = code.Trim().ToUpperInvariant();
        var coupon = await _context.Coupons
            .AsNoTracking()
            .Where(c => c.Code == normalizedCode)
            .Select(c => new CouponDto(
                c.Id,
                c.Code,
                c.Description,
                c.DiscountType,
                c.DiscountValue,
                c.MinOrderAmount,
                c.MaxDiscountAmount,
                c.UsageLimit,
                c.TimesUsed,
                c.StartDateUtc,
                c.EndDateUtc,
                c.IsActive))
            .FirstOrDefaultAsync(cancellationToken);

        if (coupon is null)
        {
            return Error.NotFound("Coupon.NotFound", $"Coupon with code '{code}' was not found.");
        }

        return Result<CouponDto>.Success(coupon);
    }

    public async Task<Result<CouponDto>> CreateCouponAsync(CreateCouponRequestDto request, CancellationToken cancellationToken = default)
    {
        var normalizedCode = request.Code.Trim().ToUpperInvariant();
        var exists = await _context.Coupons.AnyAsync(c => c.Code == normalizedCode, cancellationToken);
        if (exists)
        {
            return Error.Conflict("Coupon.DuplicateCode", $"Coupon code '{normalizedCode}' already exists.");
        }

        var coupon = Coupon.Create(
            request.Code,
            request.DiscountType,
            request.DiscountValue,
            request.Description,
            request.MinOrderAmount,
            request.MaxDiscountAmount,
            request.UsageLimit,
            request.StartDateUtc,
            request.EndDateUtc);

        _context.Coupons.Add(coupon);
        await _context.SaveChangesAsync(cancellationToken);

        return await GetCouponByIdAsync(coupon.Id, cancellationToken);
    }

    public async Task<Result<CouponDto>> UpdateCouponAsync(Guid id, UpdateCouponRequestDto request, CancellationToken cancellationToken = default)
    {
        var coupon = await _context.Coupons.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (coupon is null)
        {
            return Error.NotFound("Coupon.NotFound", $"Coupon with id '{id}' was not found.");
        }

        var normalizedCode = request.Code.Trim().ToUpperInvariant();
        var duplicate = await _context.Coupons.AnyAsync(c => c.Code == normalizedCode && c.Id != id, cancellationToken);
        if (duplicate)
        {
            return Error.Conflict("Coupon.DuplicateCode", $"Coupon code '{normalizedCode}' already exists.");
        }

        coupon.Update(
            request.Code,
            request.Description,
            request.DiscountType,
            request.DiscountValue,
            request.MinOrderAmount,
            request.MaxDiscountAmount,
            request.UsageLimit,
            request.StartDateUtc,
            request.EndDateUtc,
            request.IsActive);

        await _context.SaveChangesAsync(cancellationToken);
        return await GetCouponByIdAsync(coupon.Id, cancellationToken);
    }

    public async Task<Result> DeleteCouponAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var coupon = await _context.Coupons.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (coupon is null)
        {
            return Error.NotFound("Coupon.NotFound", $"Coupon with id '{id}' was not found.");
        }

        _context.Coupons.Remove(coupon);
        await _context.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result<decimal>> ValidateAndCalculateDiscountAsync(string code, decimal subtotal, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(code)) return Result<decimal>.Success(0m);

        var normalizedCode = code.Trim().ToUpperInvariant();
        var coupon = await _context.Coupons.FirstOrDefaultAsync(c => c.Code == normalizedCode, cancellationToken);
        if (coupon is null)
        {
            return Error.NotFound("Coupon.NotFound", $"Coupon '{code}' is invalid.");
        }

        var now = _dateTimeProvider.UtcNow;
        if (!coupon.IsValid(subtotal, now, out var errorMsg))
        {
            return Error.Validation("Coupon.Invalid", errorMsg ?? "Coupon cannot be applied.");
        }

        var discount = coupon.CalculateDiscount(subtotal);
        return Result<decimal>.Success(discount);
    }

    public async Task<Result> RecordCouponUsageAsync(string code, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(code)) return Result.Success();

        var normalizedCode = code.Trim().ToUpperInvariant();
        var coupon = await _context.Coupons.FirstOrDefaultAsync(c => c.Code == normalizedCode, cancellationToken);
        if (coupon is not null)
        {
            coupon.RecordUsage();
            await _context.SaveChangesAsync(cancellationToken);
        }

        return Result.Success();
    }
}

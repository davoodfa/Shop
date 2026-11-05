using Microsoft.EntityFrameworkCore;
using Shop.Application.Common;
using Shop.Application.Modules.Promotions;
using Shop.Domain.Modules.Orders;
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

    #region Coupons
    public async Task<Result<IReadOnlyList<CouponDto>>> GetAllCouponsAsync(CancellationToken cancellationToken = default)
    {
        var coupons = await _context.Coupons
            .Include(c => c.ApplicableProducts)
            .Include(c => c.ApplicableCategories)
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
                c.PerCustomerUsageLimit,
                c.TimesUsed,
                c.EligibilityType,
                c.StartDateUtc,
                c.EndDateUtc,
                c.IsActive,
                c.ApplicableProducts.Select(p => p.ProductId).ToList(),
                c.ApplicableCategories.Select(cat => cat.CategoryId).ToList()))
            .ToListAsync(cancellationToken);

        return Result.Success<IReadOnlyList<CouponDto>>(coupons);
    }

    public async Task<Result<CouponDto>> GetCouponByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var coupon = await _context.Coupons
            .Include(c => c.ApplicableProducts)
            .Include(c => c.ApplicableCategories)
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
                c.PerCustomerUsageLimit,
                c.TimesUsed,
                c.EligibilityType,
                c.StartDateUtc,
                c.EndDateUtc,
                c.IsActive,
                c.ApplicableProducts.Select(p => p.ProductId).ToList(),
                c.ApplicableCategories.Select(cat => cat.CategoryId).ToList()))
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
            .Include(c => c.ApplicableProducts)
            .Include(c => c.ApplicableCategories)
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
                c.PerCustomerUsageLimit,
                c.TimesUsed,
                c.EligibilityType,
                c.StartDateUtc,
                c.EndDateUtc,
                c.IsActive,
                c.ApplicableProducts.Select(p => p.ProductId).ToList(),
                c.ApplicableCategories.Select(cat => cat.CategoryId).ToList()))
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
            code: request.Code,
            discountType: request.DiscountType,
            discountValue: request.DiscountValue,
            description: request.Description,
            minOrderAmount: request.MinOrderAmount,
            maxDiscountAmount: request.MaxDiscountAmount,
            usageLimit: request.UsageLimit,
            perCustomerUsageLimit: request.PerCustomerUsageLimit,
            eligibilityType: request.EligibilityType,
            startDateUtc: request.StartDateUtc,
            endDateUtc: request.EndDateUtc);

        if (request.ApplicableProductIds != null && request.ApplicableProductIds.Count > 0)
        {
            coupon.AssignApplicableProducts(request.ApplicableProductIds);
        }

        if (request.ApplicableCategoryIds != null && request.ApplicableCategoryIds.Count > 0)
        {
            coupon.AssignApplicableCategories(request.ApplicableCategoryIds);
        }

        _context.Coupons.Add(coupon);
        await _context.SaveChangesAsync(cancellationToken);

        return await GetCouponByIdAsync(coupon.Id, cancellationToken);
    }

    public async Task<Result<CouponDto>> UpdateCouponAsync(Guid id, UpdateCouponRequestDto request, CancellationToken cancellationToken = default)
    {
        var coupon = await _context.Coupons
            .Include(c => c.ApplicableProducts)
            .Include(c => c.ApplicableCategories)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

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
            request.PerCustomerUsageLimit,
            request.EligibilityType,
            request.StartDateUtc,
            request.EndDateUtc,
            request.IsActive);

        if (request.ApplicableProductIds != null)
        {
            coupon.AssignApplicableProducts(request.ApplicableProductIds);
        }

        if (request.ApplicableCategoryIds != null)
        {
            coupon.AssignApplicableCategories(request.ApplicableCategoryIds);
        }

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

    public async Task<Result<decimal>> ValidateAndCalculateDiscountAsync(
        string code,
        decimal subtotal,
        Guid? customerId = null,
        IReadOnlyList<CartItemPromotionDto>? items = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(code)) return Result<decimal>.Success(0m);

        var normalizedCode = code.Trim().ToUpperInvariant();
        var coupon = await _context.Coupons
            .Include(c => c.ApplicableProducts)
            .Include(c => c.ApplicableCategories)
            .FirstOrDefaultAsync(c => c.Code == normalizedCode, cancellationToken);

        if (coupon is null)
        {
            return Error.NotFound("Coupon.NotFound", $"Coupon '{code}' is invalid.");
        }

        var now = _dateTimeProvider.UtcNow;

        // Check customer specific usage history
        int customerTimesUsed = 0;
        int customerOrderCount = 0;
        if (customerId.HasValue)
        {
            customerTimesUsed = await _context.CouponUsages
                .CountAsync(u => u.CouponId == coupon.Id && u.CustomerId == customerId.Value, cancellationToken);

            customerOrderCount = await _context.Orders
                .CountAsync(o => o.CustomerId == customerId.Value && o.Status != OrderStatus.Cancelled, cancellationToken);
        }

        // Check product/category scoping
        bool hasApplicableItems = true;
        decimal eligibleSubtotal = subtotal;

        var hasProductRestrictions = coupon.ApplicableProducts.Count > 0;
        var hasCategoryRestrictions = coupon.ApplicableCategories.Count > 0;

        if ((hasProductRestrictions || hasCategoryRestrictions) && items != null && items.Count > 0)
        {
            var applicableProdIds = coupon.ApplicableProducts.Select(p => p.ProductId).ToHashSet();
            var applicableCatIds = coupon.ApplicableCategories.Select(c => c.CategoryId).ToHashSet();

            var matchingItems = items.Where(i =>
                (hasProductRestrictions && applicableProdIds.Contains(i.ProductId)) ||
                (hasCategoryRestrictions && i.CategoryId.HasValue && applicableCatIds.Contains(i.CategoryId.Value))).ToList();

            if (matchingItems.Count == 0)
            {
                hasApplicableItems = false;
                eligibleSubtotal = 0m;
            }
            else
            {
                eligibleSubtotal = matchingItems.Sum(i => i.Price * i.Quantity);
            }
        }

        if (!coupon.IsValidDetailed(subtotal, customerId, customerTimesUsed, customerOrderCount, hasApplicableItems, now, out var errorMsg))
        {
            return Error.Validation("Coupon.Invalid", errorMsg ?? "Coupon cannot be applied.");
        }

        var discount = coupon.CalculateDiscount(eligibleSubtotal);
        return Result<decimal>.Success(discount);
    }

    public async Task<Result> RecordCouponUsageAsync(
        string code,
        Guid? customerId = null,
        Guid orderId = default,
        decimal discountApplied = 0m,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(code)) return Result.Success();

        var normalizedCode = code.Trim().ToUpperInvariant();
        var coupon = await _context.Coupons.FirstOrDefaultAsync(c => c.Code == normalizedCode, cancellationToken);
        if (coupon is not null)
        {
            coupon.RecordUsage(customerId, orderId, discountApplied);
            await _context.SaveChangesAsync(cancellationToken);
        }

        return Result.Success();
    }
    #endregion

    #region Promotion Campaigns & Precedence
    public async Task<Result<IReadOnlyList<PromotionCampaignDto>>> GetCampaignsAsync(bool includeInactive = false, CancellationToken cancellationToken = default)
    {
        var query = _context.PromotionCampaigns.AsNoTracking();
        if (!includeInactive) query = query.Where(p => p.IsActive);

        var campaigns = await query
            .OrderByDescending(p => p.Priority)
            .ThenByDescending(p => p.CreatedAtUtc)
            .Select(p => new PromotionCampaignDto(
                p.Id,
                p.Name,
                p.Description,
                p.DiscountType,
                p.DiscountValue,
                p.MinOrderAmount,
                p.MaxDiscountAmount,
                p.CanCombineWithCoupons,
                p.Priority,
                p.StartDateUtc,
                p.EndDateUtc,
                p.IsActive))
            .ToListAsync(cancellationToken);

        return Result.Success<IReadOnlyList<PromotionCampaignDto>>(campaigns);
    }

    public async Task<Result<PromotionCampaignDto>> GetCampaignByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var campaign = await _context.PromotionCampaigns
            .AsNoTracking()
            .Where(p => p.Id == id)
            .Select(p => new PromotionCampaignDto(
                p.Id,
                p.Name,
                p.Description,
                p.DiscountType,
                p.DiscountValue,
                p.MinOrderAmount,
                p.MaxDiscountAmount,
                p.CanCombineWithCoupons,
                p.Priority,
                p.StartDateUtc,
                p.EndDateUtc,
                p.IsActive))
            .FirstOrDefaultAsync(cancellationToken);

        if (campaign is null)
        {
            return Error.NotFound("Campaign.NotFound", $"Promotion campaign with id '{id}' was not found.");
        }

        return Result.Success(campaign);
    }

    public async Task<Result<PromotionCampaignDto>> CreateCampaignAsync(CreatePromotionCampaignRequestDto request, CancellationToken cancellationToken = default)
    {
        var campaign = PromotionCampaign.Create(
            request.Name,
            request.DiscountType,
            request.DiscountValue,
            request.Description,
            request.MinOrderAmount,
            request.MaxDiscountAmount,
            request.CanCombineWithCoupons,
            request.Priority,
            request.StartDateUtc,
            request.EndDateUtc,
            request.IsActive);

        _context.PromotionCampaigns.Add(campaign);
        await _context.SaveChangesAsync(cancellationToken);

        return await GetCampaignByIdAsync(campaign.Id, cancellationToken);
    }

    public async Task<Result<PromotionCampaignDto>> UpdateCampaignAsync(Guid id, UpdatePromotionCampaignRequestDto request, CancellationToken cancellationToken = default)
    {
        var campaign = await _context.PromotionCampaigns.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (campaign is null)
        {
            return Error.NotFound("Campaign.NotFound", $"Promotion campaign with id '{id}' was not found.");
        }

        campaign.Update(
            request.Name,
            request.Description,
            request.DiscountType,
            request.DiscountValue,
            request.MinOrderAmount,
            request.MaxDiscountAmount,
            request.CanCombineWithCoupons,
            request.Priority,
            request.StartDateUtc,
            request.EndDateUtc,
            request.IsActive);

        await _context.SaveChangesAsync(cancellationToken);
        return await GetCampaignByIdAsync(campaign.Id, cancellationToken);
    }

    public async Task<Result> DeleteCampaignAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var campaign = await _context.PromotionCampaigns.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (campaign is null)
        {
            return Error.NotFound("Campaign.NotFound", $"Promotion campaign with id '{id}' was not found.");
        }

        _context.PromotionCampaigns.Remove(campaign);
        await _context.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result<decimal>> CalculateBestCampaignDiscountAsync(decimal subtotal, bool hasCouponApplied, CancellationToken cancellationToken = default)
    {
        var now = _dateTimeProvider.UtcNow;
        var campaigns = await _context.PromotionCampaigns
            .AsNoTracking()
            .Where(p => p.IsActive)
            .OrderByDescending(p => p.Priority)
            .ToListAsync(cancellationToken);

        decimal bestDiscount = 0m;
        foreach (var c in campaigns)
        {
            if (hasCouponApplied && !c.CanCombineWithCoupons)
            {
                continue; // Cannot combine with coupons
            }

            if (c.AppliesTo(subtotal, now))
            {
                var discount = c.CalculateDiscount(subtotal);
                if (discount > bestDiscount)
                {
                    bestDiscount = discount;
                }
            }
        }

        return Result.Success(bestDiscount);
    }
    #endregion
}

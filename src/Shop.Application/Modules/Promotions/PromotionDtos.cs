using Shop.Application.Common;
using Shop.Domain.Modules.Pricing;
using Shop.Domain.Modules.Promotions;

namespace Shop.Application.Modules.Promotions;

public record CouponDto(
    Guid Id,
    string Code,
    string? Description,
    DiscountType DiscountType,
    decimal DiscountValue,
    decimal? MinOrderAmount,
    decimal? MaxDiscountAmount,
    int? UsageLimit,
    int? PerCustomerUsageLimit,
    int TimesUsed,
    CustomerEligibilityType EligibilityType,
    DateTime? StartDateUtc,
    DateTime? EndDateUtc,
    bool IsActive,
    IReadOnlyList<Guid> ApplicableProductIds,
    IReadOnlyList<Guid> ApplicableCategoryIds);

public record CreateCouponRequestDto(
    string Code,
    DiscountType DiscountType,
    decimal DiscountValue,
    string? Description = null,
    decimal? MinOrderAmount = null,
    decimal? MaxDiscountAmount = null,
    int? UsageLimit = null,
    int? PerCustomerUsageLimit = null,
    CustomerEligibilityType EligibilityType = CustomerEligibilityType.AllCustomers,
    DateTime? StartDateUtc = null,
    DateTime? EndDateUtc = null,
    IReadOnlyList<Guid>? ApplicableProductIds = null,
    IReadOnlyList<Guid>? ApplicableCategoryIds = null);

public record UpdateCouponRequestDto(
    string Code,
    string? Description,
    DiscountType DiscountType,
    decimal DiscountValue,
    decimal? MinOrderAmount,
    decimal? MaxDiscountAmount,
    int? UsageLimit,
    int? PerCustomerUsageLimit,
    CustomerEligibilityType EligibilityType,
    DateTime? StartDateUtc,
    DateTime? EndDateUtc,
    bool IsActive,
    IReadOnlyList<Guid>? ApplicableProductIds = null,
    IReadOnlyList<Guid>? ApplicableCategoryIds = null);

public record CartItemPromotionDto(
    Guid ProductId,
    Guid? CategoryId,
    decimal Price,
    int Quantity);

public record PromotionCampaignDto(
    Guid Id,
    string Name,
    string? Description,
    DiscountType DiscountType,
    decimal DiscountValue,
    decimal? MinOrderAmount,
    decimal? MaxDiscountAmount,
    bool CanCombineWithCoupons,
    int Priority,
    DateTime? StartDateUtc,
    DateTime? EndDateUtc,
    bool IsActive);

public record CreatePromotionCampaignRequestDto(
    string Name,
    DiscountType DiscountType,
    decimal DiscountValue,
    string? Description = null,
    decimal? MinOrderAmount = null,
    decimal? MaxDiscountAmount = null,
    bool CanCombineWithCoupons = false,
    int Priority = 0,
    DateTime? StartDateUtc = null,
    DateTime? EndDateUtc = null,
    bool IsActive = true);

public record UpdatePromotionCampaignRequestDto(
    string Name,
    string? Description,
    DiscountType DiscountType,
    decimal DiscountValue,
    decimal? MinOrderAmount,
    decimal? MaxDiscountAmount,
    bool CanCombineWithCoupons,
    int Priority,
    DateTime? StartDateUtc,
    DateTime? EndDateUtc,
    bool IsActive);

public interface IPromotionService
{
    // Coupons
    Task<Result<IReadOnlyList<CouponDto>>> GetAllCouponsAsync(CancellationToken cancellationToken = default);
    Task<Result<CouponDto>> GetCouponByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Result<CouponDto>> GetCouponByCodeAsync(string code, CancellationToken cancellationToken = default);
    Task<Result<CouponDto>> CreateCouponAsync(CreateCouponRequestDto request, CancellationToken cancellationToken = default);
    Task<Result<CouponDto>> UpdateCouponAsync(Guid id, UpdateCouponRequestDto request, CancellationToken cancellationToken = default);
    Task<Result> DeleteCouponAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Result<decimal>> ValidateAndCalculateDiscountAsync(
        string code,
        decimal subtotal,
        Guid? customerId = null,
        IReadOnlyList<CartItemPromotionDto>? items = null,
        CancellationToken cancellationToken = default);

    Task<Result> RecordCouponUsageAsync(
        string code,
        Guid? customerId = null,
        Guid orderId = default,
        decimal discountApplied = 0m,
        CancellationToken cancellationToken = default);

    // Campaigns
    Task<Result<IReadOnlyList<PromotionCampaignDto>>> GetCampaignsAsync(bool includeInactive = false, CancellationToken cancellationToken = default);
    Task<Result<PromotionCampaignDto>> GetCampaignByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Result<PromotionCampaignDto>> CreateCampaignAsync(CreatePromotionCampaignRequestDto request, CancellationToken cancellationToken = default);
    Task<Result<PromotionCampaignDto>> UpdateCampaignAsync(Guid id, UpdatePromotionCampaignRequestDto request, CancellationToken cancellationToken = default);
    Task<Result> DeleteCampaignAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Result<decimal>> CalculateBestCampaignDiscountAsync(decimal subtotal, bool hasCouponApplied, CancellationToken cancellationToken = default);
}

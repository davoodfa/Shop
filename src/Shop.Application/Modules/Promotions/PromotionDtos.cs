using Shop.Application.Common;
using Shop.Domain.Modules.Pricing;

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
    int TimesUsed,
    DateTime? StartDateUtc,
    DateTime? EndDateUtc,
    bool IsActive);

public record CreateCouponRequestDto(
    string Code,
    DiscountType DiscountType,
    decimal DiscountValue,
    string? Description = null,
    decimal? MinOrderAmount = null,
    decimal? MaxDiscountAmount = null,
    int? UsageLimit = null,
    DateTime? StartDateUtc = null,
    DateTime? EndDateUtc = null);

public record UpdateCouponRequestDto(
    string Code,
    string? Description,
    DiscountType DiscountType,
    decimal DiscountValue,
    decimal? MinOrderAmount,
    decimal? MaxDiscountAmount,
    int? UsageLimit,
    DateTime? StartDateUtc,
    DateTime? EndDateUtc,
    bool IsActive);

public interface IPromotionService
{
    Task<Result<IReadOnlyList<CouponDto>>> GetAllCouponsAsync(CancellationToken cancellationToken = default);
    Task<Result<CouponDto>> GetCouponByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Result<CouponDto>> GetCouponByCodeAsync(string code, CancellationToken cancellationToken = default);
    Task<Result<CouponDto>> CreateCouponAsync(CreateCouponRequestDto request, CancellationToken cancellationToken = default);
    Task<Result<CouponDto>> UpdateCouponAsync(Guid id, UpdateCouponRequestDto request, CancellationToken cancellationToken = default);
    Task<Result> DeleteCouponAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Result<decimal>> ValidateAndCalculateDiscountAsync(string code, decimal subtotal, CancellationToken cancellationToken = default);
    Task<Result> RecordCouponUsageAsync(string code, CancellationToken cancellationToken = default);
}

using Shop.Domain.Common;
using Shop.Domain.Modules.Pricing;

namespace Shop.Domain.Modules.Promotions;

public class Coupon : Entity<Guid>, IAuditableEntity, ISoftDeletable
{
    public string Code { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public DiscountType DiscountType { get; private set; } = DiscountType.Percentage;
    public decimal DiscountValue { get; private set; }
    public decimal? MinOrderAmount { get; private set; }
    public decimal? MaxDiscountAmount { get; private set; }
    public int? UsageLimit { get; private set; }
    public int TimesUsed { get; private set; } = 0;
    public DateTime? StartDateUtc { get; private set; }
    public DateTime? EndDateUtc { get; private set; }
    public bool IsActive { get; private set; } = true;

    // Auditing
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public string? CreatedBy { get; set; }
    public DateTime? LastModifiedAtUtc { get; set; }
    public string? LastModifiedBy { get; set; }

    // Soft delete
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAtUtc { get; set; }
    public string? DeletedBy { get; set; }

    private Coupon() { }

    public static Coupon Create(
        string code,
        DiscountType discountType,
        decimal discountValue,
        string? description = null,
        decimal? minOrderAmount = null,
        decimal? maxDiscountAmount = null,
        int? usageLimit = null,
        DateTime? startDateUtc = null,
        DateTime? endDateUtc = null)
    {
        if (string.IsNullOrWhiteSpace(code)) throw new ArgumentException("Coupon code is required.", nameof(code));
        if (discountValue <= 0) throw new ArgumentException("Discount value must be greater than zero.", nameof(discountValue));
        if (discountType == DiscountType.Percentage && discountValue > 100)
        {
            throw new ArgumentOutOfRangeException(nameof(discountValue), "Percentage discount cannot exceed 100%.");
        }
        if (minOrderAmount.HasValue && minOrderAmount.Value < 0)
        {
            throw new ArgumentException("Minimum order amount cannot be negative.", nameof(minOrderAmount));
        }
        if (startDateUtc.HasValue && endDateUtc.HasValue && startDateUtc.Value > endDateUtc.Value)
        {
            throw new ArgumentException("Start date cannot be after end date.");
        }

        return new Coupon
        {
            Id = Guid.NewGuid(),
            Code = code.Trim().ToUpperInvariant(),
            Description = description?.Trim(),
            DiscountType = discountType,
            DiscountValue = Math.Round(discountValue, 2, MidpointRounding.AwayFromZero),
            MinOrderAmount = minOrderAmount.HasValue ? Math.Round(minOrderAmount.Value, 2, MidpointRounding.AwayFromZero) : null,
            MaxDiscountAmount = maxDiscountAmount.HasValue ? Math.Round(maxDiscountAmount.Value, 2, MidpointRounding.AwayFromZero) : null,
            UsageLimit = usageLimit,
            TimesUsed = 0,
            StartDateUtc = startDateUtc,
            EndDateUtc = endDateUtc,
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };
    }

    public void Update(
        string code,
        string? description,
        DiscountType discountType,
        decimal discountValue,
        decimal? minOrderAmount,
        decimal? maxDiscountAmount,
        int? usageLimit,
        DateTime? startDateUtc,
        DateTime? endDateUtc,
        bool isActive)
    {
        if (string.IsNullOrWhiteSpace(code)) throw new ArgumentException("Coupon code is required.", nameof(code));
        if (discountValue <= 0) throw new ArgumentException("Discount value must be greater than zero.", nameof(discountValue));
        if (discountType == DiscountType.Percentage && discountValue > 100)
        {
            throw new ArgumentOutOfRangeException(nameof(discountValue), "Percentage discount cannot exceed 100%.");
        }
        if (startDateUtc.HasValue && endDateUtc.HasValue && startDateUtc.Value > endDateUtc.Value)
        {
            throw new ArgumentException("Start date cannot be after end date.");
        }

        Code = code.Trim().ToUpperInvariant();
        Description = description?.Trim();
        DiscountType = discountType;
        DiscountValue = Math.Round(discountValue, 2, MidpointRounding.AwayFromZero);
        MinOrderAmount = minOrderAmount.HasValue ? Math.Round(minOrderAmount.Value, 2, MidpointRounding.AwayFromZero) : null;
        MaxDiscountAmount = maxDiscountAmount.HasValue ? Math.Round(maxDiscountAmount.Value, 2, MidpointRounding.AwayFromZero) : null;
        UsageLimit = usageLimit;
        StartDateUtc = startDateUtc;
        EndDateUtc = endDateUtc;
        IsActive = isActive;
        LastModifiedAtUtc = DateTime.UtcNow;
    }

    public bool IsValid(decimal subtotal, DateTime utcNow, out string? errorMessage)
    {
        errorMessage = null;

        if (!IsActive)
        {
            errorMessage = "This coupon is inactive.";
            return false;
        }

        if (StartDateUtc.HasValue && utcNow < StartDateUtc.Value)
        {
            errorMessage = "This coupon has not started yet.";
            return false;
        }

        if (EndDateUtc.HasValue && utcNow > EndDateUtc.Value)
        {
            errorMessage = "This coupon has expired.";
            return false;
        }

        if (UsageLimit.HasValue && TimesUsed >= UsageLimit.Value)
        {
            errorMessage = "This coupon has reached its usage limit.";
            return false;
        }

        if (MinOrderAmount.HasValue && subtotal < MinOrderAmount.Value)
        {
            errorMessage = $"A minimum order of {MinOrderAmount.Value:C} is required for this coupon.";
            return false;
        }

        return true;
    }

    public decimal CalculateDiscount(decimal subtotal)
    {
        if (subtotal <= 0) return 0m;

        decimal discount = 0m;
        if (DiscountType == DiscountType.Percentage)
        {
            discount = subtotal * (DiscountValue / 100m);
        }
        else // Fixed
        {
            discount = DiscountValue;
        }

        if (MaxDiscountAmount.HasValue && discount > MaxDiscountAmount.Value)
        {
            discount = MaxDiscountAmount.Value;
        }

        return Math.Round(Math.Min(subtotal, discount), 2, MidpointRounding.AwayFromZero);
    }

    public void RecordUsage()
    {
        TimesUsed++;
        LastModifiedAtUtc = DateTime.UtcNow;
    }
}

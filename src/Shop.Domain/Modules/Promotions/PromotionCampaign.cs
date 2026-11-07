using Shop.Domain.Common;
using Shop.Domain.Modules.Pricing;

namespace Shop.Domain.Modules.Promotions;

public class PromotionCampaign : AggregateRoot<Guid>, IAuditableEntity, ISoftDeletable, IProvenanceEntity
{
    public string Name { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public DiscountType DiscountType { get; private set; } = DiscountType.Percentage;
    public decimal DiscountValue { get; private set; }
    public decimal? MinOrderAmount { get; private set; }
    public decimal? MaxDiscountAmount { get; private set; }
    public bool CanCombineWithCoupons { get; private set; } = false;
    public int Priority { get; private set; } = 0;
    public DateTime? StartDateUtc { get; private set; }
    public DateTime? EndDateUtc { get; private set; }
    public bool IsActive { get; private set; } = true;

    // Provenance
    public DataOrigin DataOrigin { get; set; } = DataOrigin.Administrator;
    public Guid? SeedBatchId { get; set; }
    public bool IsSystemProtected { get; set; } = false;

    public void SetProvenance(DataOrigin origin, Guid? seedBatchId = null, bool isProtected = false)
    {
        DataOrigin = origin;
        SeedBatchId = seedBatchId;
        IsSystemProtected = isProtected;
    }

    // Auditing
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public string? CreatedBy { get; set; }
    public DateTime? LastModifiedAtUtc { get; set; }
    public string? LastModifiedBy { get; set; }

    // Soft delete
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAtUtc { get; set; }
    public string? DeletedBy { get; set; }

    private PromotionCampaign() { }

    public static PromotionCampaign Create(
        string name,
        DiscountType discountType,
        decimal discountValue,
        string? description = null,
        decimal? minOrderAmount = null,
        decimal? maxDiscountAmount = null,
        bool canCombineWithCoupons = false,
        int priority = 0,
        DateTime? startDateUtc = null,
        DateTime? endDateUtc = null,
        bool isActive = true)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Campaign name is required.", nameof(name));
        if (discountValue <= 0)
            throw new ArgumentException("Discount value must be greater than zero.", nameof(discountValue));
        if (discountType == DiscountType.Percentage && discountValue > 100)
            throw new ArgumentOutOfRangeException(nameof(discountValue), "Percentage discount cannot exceed 100%.");

        return new PromotionCampaign
        {
            Id = Guid.NewGuid(),
            Name = name.Trim(),
            Description = description?.Trim(),
            DiscountType = discountType,
            DiscountValue = Math.Round(discountValue, 2, MidpointRounding.AwayFromZero),
            MinOrderAmount = minOrderAmount.HasValue ? Math.Round(minOrderAmount.Value, 2, MidpointRounding.AwayFromZero) : null,
            MaxDiscountAmount = maxDiscountAmount.HasValue ? Math.Round(maxDiscountAmount.Value, 2, MidpointRounding.AwayFromZero) : null,
            CanCombineWithCoupons = canCombineWithCoupons,
            Priority = priority,
            StartDateUtc = startDateUtc,
            EndDateUtc = endDateUtc,
            IsActive = isActive,
            CreatedAtUtc = DateTime.UtcNow
        };
    }

    public void Update(
        string name,
        string? description,
        DiscountType discountType,
        decimal discountValue,
        decimal? minOrderAmount,
        decimal? maxDiscountAmount,
        bool canCombineWithCoupons,
        int priority,
        DateTime? startDateUtc,
        DateTime? endDateUtc,
        bool isActive)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Campaign name is required.", nameof(name));
        if (discountValue <= 0)
            throw new ArgumentException("Discount value must be greater than zero.", nameof(discountValue));

        Name = name.Trim();
        Description = description?.Trim();
        DiscountType = discountType;
        DiscountValue = Math.Round(discountValue, 2, MidpointRounding.AwayFromZero);
        MinOrderAmount = minOrderAmount.HasValue ? Math.Round(minOrderAmount.Value, 2, MidpointRounding.AwayFromZero) : null;
        MaxDiscountAmount = maxDiscountAmount.HasValue ? Math.Round(maxDiscountAmount.Value, 2, MidpointRounding.AwayFromZero) : null;
        CanCombineWithCoupons = canCombineWithCoupons;
        Priority = priority;
        StartDateUtc = startDateUtc;
        EndDateUtc = endDateUtc;
        IsActive = isActive;
        LastModifiedAtUtc = DateTime.UtcNow;
    }

    public bool AppliesTo(decimal subtotal, DateTime utcNow)
    {
        if (!IsActive) return false;
        if (StartDateUtc.HasValue && utcNow < StartDateUtc.Value) return false;
        if (EndDateUtc.HasValue && utcNow > EndDateUtc.Value) return false;
        if (MinOrderAmount.HasValue && subtotal < MinOrderAmount.Value) return false;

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
}

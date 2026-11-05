using Shop.Domain.Common;

namespace Shop.Domain.Modules.Pricing;

public enum DiscountType
{
    Percentage = 1,
    FixedAmount = 2
}

public class PriceRule : Entity<Guid>, IAuditableEntity, ISoftDeletable
{
    public string Name { get; private set; } = string.Empty;
    public Guid? ProductVariantId { get; private set; }
    public Guid? ProductId { get; private set; }
    public DiscountType DiscountType { get; private set; } = DiscountType.Percentage;
    public decimal DiscountValue { get; private set; }
    public decimal? SpecialPrice { get; private set; }
    public DateTime? StartDateUtc { get; private set; }
    public DateTime? EndDateUtc { get; private set; }
    public int Priority { get; private set; } = 0;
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

    private PriceRule() { }

    public static PriceRule Create(
        string name,
        Guid? productVariantId = null,
        Guid? productId = null,
        DiscountType discountType = DiscountType.Percentage,
        decimal discountValue = 0m,
        decimal? specialPrice = null,
        DateTime? startDateUtc = null,
        DateTime? endDateUtc = null,
        int priority = 0)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Rule name is required.", nameof(name));
        if (discountValue < 0) throw new ArgumentException("Discount value cannot be negative.", nameof(discountValue));
        if (specialPrice.HasValue && specialPrice.Value < 0) throw new ArgumentException("Special price cannot be negative.", nameof(specialPrice));
        if (startDateUtc.HasValue && endDateUtc.HasValue && startDateUtc.Value > endDateUtc.Value)
        {
            throw new ArgumentException("Start date cannot be after end date.");
        }

        return new PriceRule
        {
            Id = Guid.NewGuid(),
            Name = name.Trim(),
            ProductVariantId = productVariantId,
            ProductId = productId,
            DiscountType = discountType,
            DiscountValue = Math.Round(discountValue, 2, MidpointRounding.AwayFromZero),
            SpecialPrice = specialPrice.HasValue ? Math.Round(specialPrice.Value, 2, MidpointRounding.AwayFromZero) : null,
            StartDateUtc = startDateUtc,
            EndDateUtc = endDateUtc,
            Priority = priority,
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };
    }

    public void Update(
        string name,
        Guid? productVariantId,
        Guid? productId,
        DiscountType discountType,
        decimal discountValue,
        decimal? specialPrice,
        DateTime? startDateUtc,
        DateTime? endDateUtc,
        int priority,
        bool isActive)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Rule name is required.", nameof(name));
        if (discountValue < 0) throw new ArgumentException("Discount value cannot be negative.", nameof(discountValue));
        if (specialPrice.HasValue && specialPrice.Value < 0) throw new ArgumentException("Special price cannot be negative.", nameof(specialPrice));
        if (startDateUtc.HasValue && endDateUtc.HasValue && startDateUtc.Value > endDateUtc.Value)
        {
            throw new ArgumentException("Start date cannot be after end date.");
        }

        Name = name.Trim();
        ProductVariantId = productVariantId;
        ProductId = productId;
        DiscountType = discountType;
        DiscountValue = Math.Round(discountValue, 2, MidpointRounding.AwayFromZero);
        SpecialPrice = specialPrice.HasValue ? Math.Round(specialPrice.Value, 2, MidpointRounding.AwayFromZero) : null;
        StartDateUtc = startDateUtc;
        EndDateUtc = endDateUtc;
        Priority = priority;
        IsActive = isActive;
        LastModifiedAtUtc = DateTime.UtcNow;
    }

    public bool IsEffectiveAt(DateTime utcNow)
    {
        if (!IsActive) return false;
        if (StartDateUtc.HasValue && utcNow < StartDateUtc.Value) return false;
        if (EndDateUtc.HasValue && utcNow > EndDateUtc.Value) return false;
        return true;
    }

    public decimal CalculateDiscount(decimal basePrice)
    {
        if (basePrice <= 0) return 0m;

        // If direct special price is given
        if (SpecialPrice.HasValue)
        {
            if (SpecialPrice.Value < basePrice)
            {
                return basePrice - SpecialPrice.Value;
            }
            return 0m;
        }

        if (DiscountType == DiscountType.Percentage)
        {
            var discount = basePrice * (DiscountValue / 100m);
            return Math.Round(Math.Min(basePrice, discount), 2, MidpointRounding.AwayFromZero);
        }
        else // Fixed amount
        {
            return Math.Round(Math.Min(basePrice, DiscountValue), 2, MidpointRounding.AwayFromZero);
        }
    }
}

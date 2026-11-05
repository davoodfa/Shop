using Shop.Domain.Common;

namespace Shop.Domain.Modules.Shipping;

public class ShippingRate : Entity<Guid>, IAuditableEntity, ISoftDeletable
{
    public Guid ShippingMethodId { get; private set; }
    public Guid? ShippingZoneId { get; private set; }
    public string RateName { get; private set; } = string.Empty;
    public decimal BaseRate { get; private set; }
    public decimal PerKgRate { get; private set; } = 0m;
    public decimal? MinWeightKg { get; private set; }
    public decimal? MaxWeightKg { get; private set; }
    public decimal? MinSubtotal { get; private set; }
    public decimal? FreeAboveSubtotal { get; private set; }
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

    public ShippingMethod ShippingMethod { get; private set; } = null!;
    public ShippingZone? ShippingZone { get; private set; }

    private ShippingRate() { }

    public static ShippingRate Create(
        Guid shippingMethodId,
        string rateName,
        decimal baseRate,
        Guid? shippingZoneId = null,
        decimal perKgRate = 0m,
        decimal? minWeightKg = null,
        decimal? maxWeightKg = null,
        decimal? minSubtotal = null,
        decimal? freeAboveSubtotal = null,
        bool isActive = true)
    {
        if (shippingMethodId == Guid.Empty)
            throw new ArgumentException("Shipping method id is required.", nameof(shippingMethodId));
        if (string.IsNullOrWhiteSpace(rateName))
            throw new ArgumentException("Rate name is required.", nameof(rateName));
        if (baseRate < 0)
            throw new ArgumentException("Base rate cannot be negative.", nameof(baseRate));
        if (perKgRate < 0)
            throw new ArgumentException("Per kg rate cannot be negative.", nameof(perKgRate));

        return new ShippingRate
        {
            Id = Guid.NewGuid(),
            ShippingMethodId = shippingMethodId,
            ShippingZoneId = shippingZoneId,
            RateName = rateName.Trim(),
            BaseRate = Math.Round(baseRate, 2, MidpointRounding.AwayFromZero),
            PerKgRate = Math.Round(perKgRate, 2, MidpointRounding.AwayFromZero),
            MinWeightKg = minWeightKg,
            MaxWeightKg = maxWeightKg,
            MinSubtotal = minSubtotal.HasValue ? Math.Round(minSubtotal.Value, 2, MidpointRounding.AwayFromZero) : null,
            FreeAboveSubtotal = freeAboveSubtotal.HasValue ? Math.Round(freeAboveSubtotal.Value, 2, MidpointRounding.AwayFromZero) : null,
            IsActive = isActive,
            CreatedAtUtc = DateTime.UtcNow
        };
    }

    public void Update(
        string rateName,
        decimal baseRate,
        Guid? shippingZoneId,
        decimal perKgRate,
        decimal? minWeightKg,
        decimal? maxWeightKg,
        decimal? minSubtotal,
        decimal? freeAboveSubtotal,
        bool isActive)
    {
        if (string.IsNullOrWhiteSpace(rateName))
            throw new ArgumentException("Rate name is required.", nameof(rateName));
        if (baseRate < 0)
            throw new ArgumentException("Base rate cannot be negative.", nameof(baseRate));
        if (perKgRate < 0)
            throw new ArgumentException("Per kg rate cannot be negative.", nameof(perKgRate));

        RateName = rateName.Trim();
        BaseRate = Math.Round(baseRate, 2, MidpointRounding.AwayFromZero);
        ShippingZoneId = shippingZoneId;
        PerKgRate = Math.Round(perKgRate, 2, MidpointRounding.AwayFromZero);
        MinWeightKg = minWeightKg;
        MaxWeightKg = maxWeightKg;
        MinSubtotal = minSubtotal.HasValue ? Math.Round(minSubtotal.Value, 2, MidpointRounding.AwayFromZero) : null;
        FreeAboveSubtotal = freeAboveSubtotal.HasValue ? Math.Round(freeAboveSubtotal.Value, 2, MidpointRounding.AwayFromZero) : null;
        IsActive = isActive;
        LastModifiedAtUtc = DateTime.UtcNow;
    }

    public bool AppliesTo(decimal subtotal, decimal weightKg)
    {
        if (!IsActive) return false;
        if (MinSubtotal.HasValue && subtotal < MinSubtotal.Value) return false;
        if (MinWeightKg.HasValue && weightKg < MinWeightKg.Value) return false;
        if (MaxWeightKg.HasValue && weightKg > MaxWeightKg.Value) return false;

        return true;
    }

    public decimal CalculateFee(decimal subtotal, decimal weightKg = 0m)
    {
        if (FreeAboveSubtotal.HasValue && subtotal >= FreeAboveSubtotal.Value)
        {
            return 0m;
        }

        var weightFee = PerKgRate * Math.Max(0m, weightKg);
        return Math.Round(BaseRate + weightFee, 2, MidpointRounding.AwayFromZero);
    }
}

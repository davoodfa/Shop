using Shop.Domain.Common;

namespace Shop.Domain.Modules.Pricing;

public class TaxRule : Entity<Guid>, IAuditableEntity, ISoftDeletable
{
    public string Name { get; private set; } = string.Empty;
    public decimal RatePercentage { get; private set; }
    public bool IsActive { get; private set; } = true;
    public bool IsDefault { get; private set; } = false;

    // Auditing
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public string? CreatedBy { get; set; }
    public DateTime? LastModifiedAtUtc { get; set; }
    public string? LastModifiedBy { get; set; }

    // Soft delete
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAtUtc { get; set; }
    public string? DeletedBy { get; set; }

    private TaxRule() { }

    public static TaxRule Create(string name, decimal ratePercentage, bool isDefault = false)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Tax rule name is required.", nameof(name));
        if (ratePercentage < 0 || ratePercentage > 100) throw new ArgumentOutOfRangeException(nameof(ratePercentage), "Tax rate must be between 0 and 100 percent.");

        return new TaxRule
        {
            Id = Guid.NewGuid(),
            Name = name.Trim(),
            RatePercentage = Math.Round(ratePercentage, 2, MidpointRounding.AwayFromZero),
            IsActive = true,
            IsDefault = isDefault,
            CreatedAtUtc = DateTime.UtcNow
        };
    }

    public void Update(string name, decimal ratePercentage, bool isDefault)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Tax rule name is required.", nameof(name));
        if (ratePercentage < 0 || ratePercentage > 100) throw new ArgumentOutOfRangeException(nameof(ratePercentage), "Tax rate must be between 0 and 100 percent.");

        Name = name.Trim();
        RatePercentage = Math.Round(ratePercentage, 2, MidpointRounding.AwayFromZero);
        IsDefault = isDefault;
        LastModifiedAtUtc = DateTime.UtcNow;
    }

    public void SetActive(bool isActive)
    {
        IsActive = isActive;
        LastModifiedAtUtc = DateTime.UtcNow;
    }

    public void SetDefault(bool isDefault)
    {
        IsDefault = isDefault;
        LastModifiedAtUtc = DateTime.UtcNow;
    }

    public decimal CalculateTax(decimal amount)
    {
        if (!IsActive || RatePercentage <= 0 || amount <= 0) return 0m;
        return Math.Round(amount * (RatePercentage / 100m), 2, MidpointRounding.AwayFromZero);
    }
}

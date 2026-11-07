using Shop.Domain.Common;

namespace Shop.Domain.Modules.Shipping;

public class ShippingMethod : Entity<Guid>, IAuditableEntity, ISoftDeletable, IProvenanceEntity
{
    public string Name { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public decimal Cost { get; private set; }
    public int EstimatedDays { get; private set; } = 3;
    public decimal? FreeAboveSubtotal { get; private set; }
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

    private ShippingMethod() { }

    public static ShippingMethod Create(
        string name,
        decimal cost,
        string? description = null,
        int estimatedDays = 3,
        decimal? freeAboveSubtotal = null)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Shipping method name is required.", nameof(name));
        if (cost < 0) throw new ArgumentException("Cost cannot be negative.", nameof(cost));

        return new ShippingMethod
        {
            Id = Guid.NewGuid(),
            Name = name.Trim(),
            Cost = Math.Round(cost, 2, MidpointRounding.AwayFromZero),
            Description = description?.Trim(),
            EstimatedDays = Math.Max(1, estimatedDays),
            FreeAboveSubtotal = freeAboveSubtotal.HasValue ? Math.Round(freeAboveSubtotal.Value, 2, MidpointRounding.AwayFromZero) : null,
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };
    }

    public void Update(string name, decimal cost, string? description, int estimatedDays, decimal? freeAboveSubtotal, bool isActive)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Shipping method name is required.", nameof(name));
        if (cost < 0) throw new ArgumentException("Cost cannot be negative.", nameof(cost));

        Name = name.Trim();
        Cost = Math.Round(cost, 2, MidpointRounding.AwayFromZero);
        Description = description?.Trim();
        EstimatedDays = Math.Max(1, estimatedDays);
        FreeAboveSubtotal = freeAboveSubtotal.HasValue ? Math.Round(freeAboveSubtotal.Value, 2, MidpointRounding.AwayFromZero) : null;
        IsActive = isActive;
        LastModifiedAtUtc = DateTime.UtcNow;
    }

    public decimal CalculateShippingFee(decimal subtotal)
    {
        if (FreeAboveSubtotal.HasValue && subtotal >= FreeAboveSubtotal.Value)
        {
            return 0m;
        }

        return Cost;
    }
}

public class Address : ValueObject
{
    public string FullName { get; } = string.Empty;
    public string StreetLine1 { get; } = string.Empty;
    public string? StreetLine2 { get; }
    public string City { get; } = string.Empty;
    public string? StateOrProvince { get; }
    public string PostalCode { get; } = string.Empty;
    public string Country { get; } = string.Empty;
    public string PhoneNumber { get; } = string.Empty;

    private Address() { }

    public Address(
        string fullName,
        string streetLine1,
        string city,
        string postalCode,
        string country,
        string phoneNumber,
        string? streetLine2 = null,
        string? stateOrProvince = null)
    {
        FullName = fullName.Trim();
        StreetLine1 = streetLine1.Trim();
        StreetLine2 = streetLine2?.Trim();
        City = city.Trim();
        StateOrProvince = stateOrProvince?.Trim();
        PostalCode = postalCode.Trim();
        Country = country.Trim();
        PhoneNumber = phoneNumber.Trim();
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return FullName.ToLowerInvariant();
        yield return StreetLine1.ToLowerInvariant();
        yield return StreetLine2?.ToLowerInvariant();
        yield return City.ToLowerInvariant();
        yield return StateOrProvince?.ToLowerInvariant();
        yield return PostalCode.ToLowerInvariant();
        yield return Country.ToLowerInvariant();
        yield return PhoneNumber;
    }
}

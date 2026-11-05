using Shop.Domain.Common;

namespace Shop.Domain.Modules.Shipping;

public class ShippingZone : Entity<Guid>, IAuditableEntity, ISoftDeletable
{
    public string Name { get; private set; } = string.Empty;
    public string? Country { get; private set; }
    public string? StateOrProvince { get; private set; }
    public string? City { get; private set; }
    public string? PostalCodePattern { get; private set; }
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

    private readonly List<ShippingRate> _rates = new();
    public IReadOnlyCollection<ShippingRate> Rates => _rates;

    private ShippingZone() { }

    public static ShippingZone Create(
        string name,
        string? country = null,
        string? stateOrProvince = null,
        string? city = null,
        string? postalCodePattern = null,
        bool isActive = true)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Zone name is required.", nameof(name));

        return new ShippingZone
        {
            Id = Guid.NewGuid(),
            Name = name.Trim(),
            Country = country?.Trim(),
            StateOrProvince = stateOrProvince?.Trim(),
            City = city?.Trim(),
            PostalCodePattern = postalCodePattern?.Trim(),
            IsActive = isActive,
            CreatedAtUtc = DateTime.UtcNow
        };
    }

    public void Update(
        string name,
        string? country,
        string? stateOrProvince,
        string? city,
        string? postalCodePattern,
        bool isActive)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Zone name is required.", nameof(name));

        Name = name.Trim();
        Country = country?.Trim();
        StateOrProvince = stateOrProvince?.Trim();
        City = city?.Trim();
        PostalCodePattern = postalCodePattern?.Trim();
        IsActive = isActive;
        LastModifiedAtUtc = DateTime.UtcNow;
    }

    public bool IsMatch(string? country, string? stateOrProvince, string? city, string? postalCode)
    {
        if (!IsActive) return false;

        if (!string.IsNullOrWhiteSpace(Country) && !string.Equals(Country, "*", StringComparison.OrdinalIgnoreCase))
        {
            if (string.IsNullOrWhiteSpace(country) || !string.Equals(Country, country.Trim(), StringComparison.OrdinalIgnoreCase))
                return false;
        }

        if (!string.IsNullOrWhiteSpace(StateOrProvince) && !string.Equals(StateOrProvince, "*", StringComparison.OrdinalIgnoreCase))
        {
            if (string.IsNullOrWhiteSpace(stateOrProvince) || !string.Equals(StateOrProvince, stateOrProvince.Trim(), StringComparison.OrdinalIgnoreCase))
                return false;
        }

        if (!string.IsNullOrWhiteSpace(City) && !string.Equals(City, "*", StringComparison.OrdinalIgnoreCase))
        {
            if (string.IsNullOrWhiteSpace(city) || !string.Equals(City, city.Trim(), StringComparison.OrdinalIgnoreCase))
                return false;
        }

        if (!string.IsNullOrWhiteSpace(PostalCodePattern) && !string.Equals(PostalCodePattern, "*", StringComparison.OrdinalIgnoreCase))
        {
            if (string.IsNullOrWhiteSpace(postalCode))
                return false;

            var pattern = PostalCodePattern.Trim();
            if (pattern.EndsWith('*'))
            {
                var prefix = pattern[..^1];
                if (!postalCode.Trim().StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                    return false;
            }
            else if (!string.Equals(pattern, postalCode.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
        }

        return true;
    }
}

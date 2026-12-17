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

        if (!string.IsNullOrWhiteSpace(Country) && !string.Equals(Country.Trim(), "*", StringComparison.OrdinalIgnoreCase))
        {
            if (!AreCountriesEquivalent(Country, country))
                return false;
        }

        if (!string.IsNullOrWhiteSpace(StateOrProvince) && !string.Equals(StateOrProvince.Trim(), "*", StringComparison.OrdinalIgnoreCase))
        {
            if (string.IsNullOrWhiteSpace(stateOrProvince) ||
                !string.Equals(NormalizeLocationName(StateOrProvince, stripProvincePrefix: true), NormalizeLocationName(stateOrProvince, stripProvincePrefix: true), StringComparison.OrdinalIgnoreCase))
                return false;
        }

        if (!string.IsNullOrWhiteSpace(City) && !string.Equals(City.Trim(), "*", StringComparison.OrdinalIgnoreCase))
        {
            if (string.IsNullOrWhiteSpace(city) ||
                !string.Equals(NormalizeLocationName(City, stripProvincePrefix: false), NormalizeLocationName(city, stripProvincePrefix: false), StringComparison.OrdinalIgnoreCase))
                return false;
        }

        if (!string.IsNullOrWhiteSpace(PostalCodePattern) && !string.Equals(PostalCodePattern.Trim(), "*", StringComparison.OrdinalIgnoreCase))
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

    /// <summary>
    /// Higher score means a more specific zone (PostalCode > City > StateOrProvince > Country).
    /// </summary>
    public int GetSpecificityScore()
    {
        var score = 0;
        if (!string.IsNullOrWhiteSpace(Country) && !string.Equals(Country.Trim(), "*", StringComparison.OrdinalIgnoreCase))
            score += 1;
        if (!string.IsNullOrWhiteSpace(StateOrProvince) && !string.Equals(StateOrProvince.Trim(), "*", StringComparison.OrdinalIgnoreCase))
            score += 10;
        if (!string.IsNullOrWhiteSpace(City) && !string.Equals(City.Trim(), "*", StringComparison.OrdinalIgnoreCase))
            score += 100;
        if (!string.IsNullOrWhiteSpace(PostalCodePattern) && !string.Equals(PostalCodePattern.Trim(), "*", StringComparison.OrdinalIgnoreCase))
            score += 1000;
        return score;
    }

    private static bool AreCountriesEquivalent(string zoneCountry, string? addressCountry)
    {
        if (string.IsNullOrWhiteSpace(addressCountry))
            return false;

        var normZone = NormalizeLocationName(zoneCountry, stripProvincePrefix: false);
        var normAddr = NormalizeLocationName(addressCountry, stripProvincePrefix: false);

        if (string.Equals(normZone, normAddr, StringComparison.OrdinalIgnoreCase))
            return true;

        var iranAliases = new[] { "iran", "ir", "ایران", "islamic republic of iran", "جمهوری اسلامی ایران" };
        var zoneIsIran = iranAliases.Contains(normZone, StringComparer.OrdinalIgnoreCase);
        var addrIsIran = iranAliases.Contains(normAddr, StringComparer.OrdinalIgnoreCase);
        return zoneIsIran && addrIsIran;
    }

    private static string NormalizeLocationName(string value, bool stripProvincePrefix)
    {
        var normalized = value.Trim()
            .Replace('ي', 'ی')
            .Replace('ك', 'ک')
            .Replace('\u200c', ' ');

        if (stripProvincePrefix && normalized.StartsWith("استان ", StringComparison.Ordinal))
        {
            normalized = normalized["استان ".Length..].Trim();
        }

        return normalized;
    }
}

using Shop.Domain.Common;

namespace Shop.Domain.Modules.Identity;

public class CustomerAddress : Entity<Guid>, IAuditableEntity, ISoftDeletable
{
    public Guid UserId { get; private set; }
    public string Title { get; private set; } = "آدرس من";
    public string FullName { get; private set; } = string.Empty;
    public string PhoneNumber { get; private set; } = string.Empty;
    public string Country { get; private set; } = "ایران";
    public string StateOrProvince { get; private set; } = string.Empty;
    public string City { get; private set; } = string.Empty;
    public string StreetLine1 { get; private set; } = string.Empty;
    public string? StreetLine2 { get; private set; }
    public string PostalCode { get; private set; } = string.Empty;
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

    public User User { get; private set; } = null!;

    private CustomerAddress() { }

    public static CustomerAddress Create(
        Guid userId,
        string fullName,
        string phoneNumber,
        string stateOrProvince,
        string city,
        string streetLine1,
        string postalCode,
        string? title = null,
        string? streetLine2 = null,
        string country = "ایران",
        bool isDefault = false)
    {
        if (userId == Guid.Empty) throw new ArgumentException("UserId is required.", nameof(userId));
        if (string.IsNullOrWhiteSpace(fullName)) throw new ArgumentException("FullName is required.", nameof(fullName));
        if (string.IsNullOrWhiteSpace(phoneNumber)) throw new ArgumentException("PhoneNumber is required.", nameof(phoneNumber));
        if (string.IsNullOrWhiteSpace(stateOrProvince)) throw new ArgumentException("State/Province is required.", nameof(stateOrProvince));
        if (string.IsNullOrWhiteSpace(city)) throw new ArgumentException("City is required.", nameof(city));
        if (string.IsNullOrWhiteSpace(streetLine1)) throw new ArgumentException("Street line 1 is required.", nameof(streetLine1));
        if (string.IsNullOrWhiteSpace(postalCode)) throw new ArgumentException("Postal code is required.", nameof(postalCode));

        return new CustomerAddress
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Title = string.IsNullOrWhiteSpace(title) ? "آدرس من" : title.Trim(),
            FullName = fullName.Trim(),
            PhoneNumber = phoneNumber.Trim(),
            Country = string.IsNullOrWhiteSpace(country) ? "ایران" : country.Trim(),
            StateOrProvince = stateOrProvince.Trim(),
            City = city.Trim(),
            StreetLine1 = streetLine1.Trim(),
            StreetLine2 = streetLine2?.Trim(),
            PostalCode = postalCode.Trim(),
            IsDefault = isDefault,
            CreatedAtUtc = DateTime.UtcNow
        };
    }

    public void Update(
        string fullName,
        string phoneNumber,
        string stateOrProvince,
        string city,
        string streetLine1,
        string postalCode,
        string? title = null,
        string? streetLine2 = null,
        string country = "ایران",
        bool isDefault = false)
    {
        if (string.IsNullOrWhiteSpace(fullName)) throw new ArgumentException("FullName is required.", nameof(fullName));
        if (string.IsNullOrWhiteSpace(phoneNumber)) throw new ArgumentException("PhoneNumber is required.", nameof(phoneNumber));
        if (string.IsNullOrWhiteSpace(stateOrProvince)) throw new ArgumentException("State/Province is required.", nameof(stateOrProvince));
        if (string.IsNullOrWhiteSpace(city)) throw new ArgumentException("City is required.", nameof(city));
        if (string.IsNullOrWhiteSpace(streetLine1)) throw new ArgumentException("Street line 1 is required.", nameof(streetLine1));
        if (string.IsNullOrWhiteSpace(postalCode)) throw new ArgumentException("Postal code is required.", nameof(postalCode));

        Title = string.IsNullOrWhiteSpace(title) ? "آدرس من" : title.Trim();
        FullName = fullName.Trim();
        PhoneNumber = phoneNumber.Trim();
        Country = string.IsNullOrWhiteSpace(country) ? "ایران" : country.Trim();
        StateOrProvince = stateOrProvince.Trim();
        City = city.Trim();
        StreetLine1 = streetLine1.Trim();
        StreetLine2 = streetLine2?.Trim();
        PostalCode = postalCode.Trim();
        IsDefault = isDefault;
        LastModifiedAtUtc = DateTime.UtcNow;
    }

    public void SetDefault(bool isDefault)
    {
        IsDefault = isDefault;
        LastModifiedAtUtc = DateTime.UtcNow;
    }
}

using Shop.Domain.Common;
using Shop.Domain.Modules.Shipping;

namespace Shop.Domain.Modules.Orders;

public class OrderAddressSnapshot : ValueObject
{
    public string FullName { get; } = string.Empty;
    public string StreetLine1 { get; } = string.Empty;
    public string? StreetLine2 { get; }
    public string City { get; } = string.Empty;
    public string? StateOrProvince { get; }
    public string PostalCode { get; } = string.Empty;
    public string Country { get; } = string.Empty;
    public string PhoneNumber { get; } = string.Empty;

    private OrderAddressSnapshot() { }

    public OrderAddressSnapshot(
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

    public static OrderAddressSnapshot FromAddress(Address address)
    {
        return new OrderAddressSnapshot(
            address.FullName,
            address.StreetLine1,
            address.City,
            address.PostalCode,
            address.Country,
            address.PhoneNumber,
            address.StreetLine2,
            address.StateOrProvince);
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return FullName;
        yield return StreetLine1;
        yield return StreetLine2;
        yield return City;
        yield return StateOrProvince;
        yield return PostalCode;
        yield return Country;
        yield return PhoneNumber;
    }
}

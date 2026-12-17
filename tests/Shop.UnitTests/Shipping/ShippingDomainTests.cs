using FluentAssertions;
using Shop.Domain.Modules.Shipping;
using Xunit;

namespace Shop.UnitTests.Shipping;

public class ShippingDomainTests
{
    [Fact]
    public void ShippingZone_IsMatch_ShouldCorrectlyMatchAddressPatterns()
    {
        var tehranZone = ShippingZone.Create(
            name: "Tehran Province",
            country: "Iran",
            stateOrProvince: "Tehran",
            city: null,
            postalCodePattern: "19*");

        // Matching address
        tehranZone.IsMatch("Iran", "Tehran", "Tehran City", "1987654321").Should().BeTrue();

        // Non-matching postal code
        tehranZone.IsMatch("Iran", "Tehran", "Tehran City", "1487654321").Should().BeFalse();

        // Non-matching province
        tehranZone.IsMatch("Iran", "Isfahan", "Isfahan", "1987654321").Should().BeFalse();

        // Inactive zone should not match
        tehranZone.Update("Tehran Province", "Iran", "Tehran", null, "19*", isActive: false);
        tehranZone.IsMatch("Iran", "Tehran", "Tehran City", "1987654321").Should().BeFalse();
    }

    [Fact]
    public void ShippingRate_CalculateFee_WithWeightAndFreeThreshold_ShouldCalculateAccurately()
    {
        var rate = ShippingRate.Create(
            shippingMethodId: Guid.NewGuid(),
            rateName: "Heavy Freight",
            baseRate: 20.00m,
            perKgRate: 5.00m,
            minWeightKg: 1.0m,
            maxWeightKg: 100.0m,
            freeAboveSubtotal: 200.00m);

        // 1. Weight calculation: base 20 + (5 * 3kg) = 35.00
        rate.CalculateFee(subtotal: 100.00m, weightKg: 3.0m).Should().Be(35.00m);

        // 2. Free threshold reached ($250 > $200 freeAboveSubtotal) -> fee is 0
        rate.CalculateFee(subtotal: 250.00m, weightKg: 10.0m).Should().Be(0m);
    }

    [Fact]
    public void Shipment_Lifecycle_ShouldAdvanceStatusAndTimestamps()
    {
        var shipment = Shipment.Create(
            orderId: Guid.NewGuid(),
            orderNumber: "ORD-20261105-0100",
            shippingMethodId: Guid.NewGuid(),
            shippingMethodName: "Tipax Express",
            carrier: "Tipax",
            trackingNumber: "TPX-12345678",
            trackingUrl: "https://tracking.tipax.ir/TPX-12345678");

        shipment.Status.Should().Be(ShippingStatus.Pending);
        shipment.Carrier.Should().Be("Tipax");

        // Add item
        var item = shipment.AddItem(Guid.NewGuid(), Guid.NewGuid(), "SKU-PROD-1", "Gaming Mouse", quantity: 2);
        shipment.Items.Should().HaveCount(1);
        item.Quantity.Should().Be(2);

        // Advance to InTransit
        shipment.MarkAsInTransit();
        shipment.Status.Should().Be(ShippingStatus.InTransit);
        shipment.ShippedAtUtc.Should().NotBeNull();

        // Advance to OutForDelivery
        shipment.MarkAsOutForDelivery();
        shipment.Status.Should().Be(ShippingStatus.OutForDelivery);

        // Deliver
        shipment.MarkAsDelivered("Delivered to security desk");
        shipment.Status.Should().Be(ShippingStatus.Delivered);
        shipment.DeliveredAtUtc.Should().NotBeNull();
        shipment.Notes.Should().Be("Delivered to security desk");
    }

    [Fact]
    public void ShippingZone_IranAndProvinceMatching_ShouldPreferSpecificProvinceZoneOverCountryWildcard()
    {
        var qomZone = ShippingZone.Create(
            name: "قم",
            country: "ایران",
            stateOrProvince: "قم",
            city: "قم",
            postalCodePattern: null);

        var otherProvincesZone = ShippingZone.Create(
            name: "سایر استان ها",
            country: "ایران",
            stateOrProvince: null,
            city: null,
            postalCodePattern: null);

        qomZone.IsMatch("Iran", "قم", "قم", "3752851125").Should().BeTrue();
        otherProvincesZone.IsMatch("Iran", "قم", "قم", "3752851125").Should().BeTrue();
        qomZone.GetSpecificityScore().Should().BeGreaterThan(otherProvincesZone.GetSpecificityScore());
    }
}

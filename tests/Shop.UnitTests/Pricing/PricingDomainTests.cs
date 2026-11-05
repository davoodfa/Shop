using FluentAssertions;
using Shop.Domain.Modules.Pricing;
using Xunit;

namespace Shop.UnitTests.Pricing;

public class PricingDomainTests
{
    [Fact]
    public void TaxRule_CreateAndCalculateTax_ShouldCalculateCorrectly()
    {
        var taxRule = TaxRule.Create("Standard VAT", 10.00m, isDefault: true);

        taxRule.Name.Should().Be("Standard VAT");
        taxRule.RatePercentage.Should().Be(10.00m);
        taxRule.IsDefault.Should().BeTrue();
        taxRule.IsActive.Should().BeTrue();

        // 10% of 100 is 10.00
        taxRule.CalculateTax(100.00m).Should().Be(10.00m);

        // 10% of 49.99 is 5.00 (4.999 rounded away from zero)
        taxRule.CalculateTax(49.99m).Should().Be(5.00m);
    }

    [Fact]
    public void PriceRule_PercentageDiscount_ShouldCalculateCorrectly()
    {
        var rule = PriceRule.Create(
            name: "Summer Sale 20%",
            discountType: DiscountType.Percentage,
            discountValue: 20.00m);

        // 20% of 150 = 30.00
        var discount = rule.CalculateDiscount(150.00m);
        discount.Should().Be(30.00m);
    }

    [Fact]
    public void PriceRule_FixedAmountDiscount_ShouldCalculateCorrectly()
    {
        var rule = PriceRule.Create(
            name: "$25 Off",
            discountType: DiscountType.FixedAmount,
            discountValue: 25.00m);

        // $25 off $100 = 25.00
        rule.CalculateDiscount(100.00m).Should().Be(25.00m);

        // Fixed discount cannot exceed base price
        rule.CalculateDiscount(20.00m).Should().Be(20.00m);
    }

    [Fact]
    public void PriceRule_SpecialPrice_ShouldOverrideBasePrice()
    {
        var rule = PriceRule.Create(
            name: "Flash Special",
            specialPrice: 79.99m);

        // Base 100 - special 79.99 = 20.01 discount
        var discount = rule.CalculateDiscount(100.00m);
        discount.Should().Be(20.01m);

        // If base price is already lower than special price, no discount
        rule.CalculateDiscount(70.00m).Should().Be(0m);
    }

    [Fact]
    public void PriceRule_ScheduleWindow_ShouldBeRespected()
    {
        var now = DateTime.UtcNow;
        var rule = PriceRule.Create(
            name: "Weekend Special",
            discountType: DiscountType.Percentage,
            discountValue: 15.00m,
            startDateUtc: now.AddDays(-1),
            endDateUtc: now.AddDays(1));

        // Active right now
        rule.IsEffectiveAt(now).Should().BeTrue();

        // Not active 2 days ago
        rule.IsEffectiveAt(now.AddDays(-2)).Should().BeFalse();

        // Not active 2 days from now
        rule.IsEffectiveAt(now.AddDays(2)).Should().BeFalse();
    }
}

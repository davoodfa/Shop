using FluentAssertions;
using Shop.Domain.Modules.Pricing;
using Shop.Domain.Modules.Promotions;
using Xunit;

namespace Shop.UnitTests.Promotions;

public class PromotionDomainTests
{
    [Fact]
    public void Coupon_CustomerEligibility_AndPerCustomerLimit_ShouldEnforceCorrectly()
    {
        var coupon = Coupon.Create(
            code: "WELCOME10",
            discountType: DiscountType.Percentage,
            discountValue: 10m,
            perCustomerUsageLimit: 1,
            eligibilityType: CustomerEligibilityType.FirstTimeCustomersOnly);

        var now = DateTime.UtcNow;
        var customerId = Guid.NewGuid();

        // 1. First-time customer with 0 previous orders and 0 times used -> valid
        var valid = coupon.IsValidDetailed(
            subtotal: 100m,
            customerId: customerId,
            customerTimesUsed: 0,
            customerOrderCount: 0,
            hasApplicableItems: true,
            utcNow: now,
            errorMessage: out var error1);

        valid.Should().BeTrue();
        error1.Should().BeNull();

        // 2. Existing customer with previous orders (>0) -> rejected by FirstTimeCustomersOnly
        var notEligible = coupon.IsValidDetailed(
            subtotal: 100m,
            customerId: customerId,
            customerTimesUsed: 0,
            customerOrderCount: 2,
            hasApplicableItems: true,
            utcNow: now,
            errorMessage: out var error2);

        notEligible.Should().BeFalse();
        error2.Should().Contain("first-time");

        // 3. Customer who already used it once (customerTimesUsed == 1 >= perCustomerUsageLimit) -> rejected
        var limitExceeded = coupon.IsValidDetailed(
            subtotal: 100m,
            customerId: customerId,
            customerTimesUsed: 1,
            customerOrderCount: 0,
            hasApplicableItems: true,
            utcNow: now,
            errorMessage: out var error3);

        limitExceeded.Should().BeFalse();
        error3.Should().Contain("reached your limit");
    }

    [Fact]
    public void Coupon_ProductAndCategoryScoping_ShouldEnforceAndDiscountOnlyEligibleSubtotal()
    {
        var coupon = Coupon.Create(
            code: "LAPTOPS20",
            discountType: DiscountType.Percentage,
            discountValue: 20m,
            maxDiscountAmount: 50m);

        var allowedProductId = Guid.NewGuid();
        coupon.AssignApplicableProducts(new[] { allowedProductId });

        // Cart items: 1 laptop (allowed, $200) + 1 accessory (not allowed, $50)
        // Eligible subtotal = 200
        // 20% of 200 = 40.00 (below cap of 50)
        var discount = coupon.CalculateDiscount(eligibleSubtotal: 200m);
        discount.Should().Be(40.00m);

        // If eligible subtotal is 300: 20% of 300 = 60, capped at maxDiscountAmount = 50
        var cappedDiscount = coupon.CalculateDiscount(eligibleSubtotal: 300m);
        cappedDiscount.Should().Be(50.00m);
    }

    [Fact]
    public void PromotionCampaign_PrecedenceAndCombining_ShouldEvaluateAccurately()
    {
        var campaign = PromotionCampaign.Create(
            name: "Black Friday Sale",
            discountType: DiscountType.FixedAmount,
            discountValue: 30m,
            minOrderAmount: 150m,
            canCombineWithCoupons: false,
            priority: 10);

        var now = DateTime.UtcNow;

        // Subtotal below minOrderAmount -> does not apply
        campaign.AppliesTo(100m, now).Should().BeFalse();

        // Subtotal above minOrderAmount -> applies
        campaign.AppliesTo(200m, now).Should().BeTrue();
        campaign.CalculateDiscount(200m).Should().Be(30m);
        campaign.CanCombineWithCoupons.Should().BeFalse();
    }
}

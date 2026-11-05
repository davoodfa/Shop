using FluentAssertions;
using Shop.Domain.Modules.Notifications;
using Shop.Domain.Modules.Reviews;
using Xunit;

namespace Shop.UnitTests.ReportsAndReviews;

public class ReportsAndReviewsDomainTests
{
    [Fact]
    public void ProductReview_Create_ValidParameters_ShouldInitializeCorrectly()
    {
        var productId = Guid.NewGuid();
        var customerId = Guid.NewGuid();

        var review = ProductReview.Create(
            productId,
            customerId,
            "رضا مرادی",
            5,
            "عالی بود",
            "کیفیت بسیار عالی و ارزش خرید بالا.",
            isVerifiedPurchase: true);

        review.ProductId.Should().Be(productId);
        review.CustomerId.Should().Be(customerId);
        review.Rating.Should().Be(5);
        review.Status.Should().Be(ReviewStatus.Pending);
        review.IsVerifiedPurchase.Should().BeTrue();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    [InlineData(-1)]
    public void ProductReview_Create_InvalidRating_ShouldThrowArgumentOutOfRangeException(int invalidRating)
    {
        var act = () => ProductReview.Create(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "تستر",
            invalidRating,
            "عنوان",
            "نظر تستی",
            false);

        act.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void ProductReview_Approve_And_Reject_ShouldTransitionStatus()
    {
        var review = ProductReview.Create(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "کاربر",
            4,
            null,
            "نظر خوب بود",
            false);

        review.Approve("AdminUser");
        review.Status.Should().Be(ReviewStatus.Approved);
        review.ModeratedBy.Should().Be("AdminUser");
        review.ModeratedAtUtc.Should().NotBeNull();

        review.Reject("نامناسب", "AdminUser");
        review.Status.Should().Be(ReviewStatus.Rejected);
        review.RejectionReason.Should().Be("نامناسب");
    }

    [Fact]
    public void NotificationTemplate_Render_ShouldReplaceTokens()
    {
        var template = NotificationTemplate.Create(
            "OrderPlaced",
            NotificationChannel.Sms,
            null,
            "مشتری گرامی {CustomerName}، سفارش شما به شماره {OrderNumber} با مبلغ {Amount} ثبت شد.",
            "fa");

        var tokens = new Dictionary<string, string>
        {
            ["CustomerName"] = "احمد رضایی",
            ["OrderNumber"] = "ORD-12345",
            ["Amount"] = "500,000"
        };

        var (_, body) = template.Render(tokens);

        body.Should().Be("مشتری گرامی احمد رضایی، سفارش شما به شماره ORD-12345 با مبلغ 500,000 ثبت شد.");
    }
}

using FluentAssertions;
using Shop.Application.Modules.Payments;
using Shop.Infrastructure.Services.Payments;
using Xunit;

namespace Shop.IntegrationTests.Controllers;

public class ZarinPalPaymentProviderTests
{
    private readonly ZarinPalPaymentProvider _provider = new();

    [Fact]
    public async Task InitiatePaymentAsync_ShouldReturnStandardZarinPalAuthorityAndRedirectUrl()
    {
        var request = new ProviderPaymentInitiationRequest(
            PaymentId: Guid.NewGuid(),
            TrackingNumber: "PAY-12345",
            OrderNumber: "ORD-12345",
            Amount: 250000m,
            Currency: "IRR",
            CustomerEmail: "customer@tazechin.ir",
            CustomerPhone: "09121112233",
            CallbackUrl: "https://shop.local/callback",
            Description: "Payment for order ORD-12345");

        var result = await _provider.InitiatePaymentAsync(request);

        result.IsSuccess.Should().BeTrue();
        result.Value.Authority.Should().StartWith("A00");
        result.Value.RedirectUrl.Should().Contain(result.Value.Authority);
        result.Value.RedirectUrl.Should().Contain("https://payment.zarinpal.com/pg/StartPay/");
    }

    [Fact]
    public async Task VerifyPaymentAsync_WhenStatusIsSuccess_ShouldReturnValidRrnAndMaskedCard()
    {
        var request = new ProviderPaymentVerificationRequest(
            PaymentId: Guid.NewGuid(),
            TrackingNumber: "PAY-12345",
            ExpectedAmount: 250000m,
            Currency: "IRR",
            Authority: "A00000000000000000000000000000000000",
            ProviderTransactionId: "ZP-123",
            Status: "OK",
            CallbackParameters: null);

        var result = await _provider.VerifyPaymentAsync(request);

        result.IsSuccess.Should().BeTrue();
        result.Value.IsSuccess.Should().BeTrue();
        result.Value.ReferenceNumber.Should().StartWith("RRN-");
        result.Value.MaskedCardNumber.Should().NotBeNullOrWhiteSpace();
        result.Value.CardHolderName.Should().NotBeNullOrWhiteSpace();
    }

    [Theory]
    [InlineData("NOK")]
    [InlineData("FAIL")]
    [InlineData("CANCELLED")]
    [InlineData("0")]
    public async Task VerifyPaymentAsync_WhenStatusIsFailedOrCancelled_ShouldReturnFailureWithPersianMessage(string status)
    {
        var request = new ProviderPaymentVerificationRequest(
            PaymentId: Guid.NewGuid(),
            TrackingNumber: "PAY-12345",
            ExpectedAmount: 250000m,
            Currency: "IRR",
            Authority: "A00000000000000000000000000000000000",
            ProviderTransactionId: "ZP-123",
            Status: status,
            CallbackParameters: null);

        var result = await _provider.VerifyPaymentAsync(request);

        result.IsSuccess.Should().BeTrue();
        result.Value.IsSuccess.Should().BeFalse();
        result.Value.ErrorMessage.Should().Contain("لغو");
    }

    [Fact]
    public async Task VerifyPaymentAsync_WhenAuthorityIsInvalid_ShouldReturnValidationError()
    {
        var request = new ProviderPaymentVerificationRequest(
            PaymentId: Guid.NewGuid(),
            TrackingNumber: "PAY-12345",
            ExpectedAmount: 250000m,
            Currency: "IRR",
            Authority: "INVALID-AUTH-TOKEN",
            ProviderTransactionId: "ZP-123",
            Status: "OK",
            CallbackParameters: null);

        var result = await _provider.VerifyPaymentAsync(request);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Payment.InvalidAuthority");
    }

    [Fact]
    public async Task RefundPaymentAsync_ShouldReturnValidRefundReference()
    {
        var request = new ProviderPaymentRefundRequest(
            PaymentId: Guid.NewGuid(),
            TrackingNumber: "PAY-12345",
            RefundAmount: 100000m,
            Currency: "IRR",
            ReferenceNumber: "RRN-123456",
            Reason: "Customer return");

        var result = await _provider.RefundPaymentAsync(request);

        result.IsSuccess.Should().BeTrue();
        result.Value.IsSuccess.Should().BeTrue();
        result.Value.RefundReferenceNumber.Should().StartWith("RFND-ZP-");
    }
}

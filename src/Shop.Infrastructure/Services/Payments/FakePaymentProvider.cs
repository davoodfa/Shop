using Shop.Application.Common;
using Shop.Application.Modules.Payments;

namespace Shop.Infrastructure.Services.Payments;

public class FakePaymentProvider : IPaymentProvider
{
    public string ProviderName => "Fake";
    public string DisplayName => "Test / Sandbox Gateway";
    public string Description => "Simulated payment provider for development and testing environments.";

    public Task<Result<ProviderPaymentInitiationResponse>> InitiatePaymentAsync(
        ProviderPaymentInitiationRequest request,
        CancellationToken cancellationToken = default)
    {
        var authority = $"FAKE-AUTH-{Guid.NewGuid():N}";
        var redirectUrl = PaymentCallbackUrl.AppendQuery(
            request.CallbackUrl,
            ("authority", authority),
            ("tracking", request.TrackingNumber));

        var response = new ProviderPaymentInitiationResponse(
            IsSuccess: true,
            Authority: authority,
            RedirectUrl: redirectUrl,
            ProviderTransactionId: $"TRX-{Guid.NewGuid():N}",
            ErrorMessage: null);

        return Task.FromResult(Result.Success(response));
    }

    public Task<Result<ProviderPaymentVerificationResponse>> VerifyPaymentAsync(
        ProviderPaymentVerificationRequest request,
        CancellationToken cancellationToken = default)
    {
        // 1. Check for simulated failure indicators in Authority or Status
        var status = request.Status?.Trim().ToUpperInvariant();
        if (status == "NOK" || status == "FAIL" || status == "CANCELLED" || status == "0")
        {
            return Task.FromResult(Result.Success(new ProviderPaymentVerificationResponse(
                IsSuccess: false,
                ReferenceNumber: null,
                MaskedCardNumber: null,
                CardHolderName: null,
                ProviderTransactionId: request.ProviderTransactionId,
                ErrorMessage: "Transaction was rejected or cancelled by the user at the gateway.",
                RawResponse: "{ \"status\": \"FAILED\", \"code\": -1 }")));
        }

        if (request.Authority != null && request.Authority.StartsWith("INVALID", StringComparison.OrdinalIgnoreCase))
        {
            return Task.FromResult(Result.Failure<ProviderPaymentVerificationResponse>(
                Error.Validation("Payment.InvalidAuthority", "Invalid or expired gateway authority token.")));
        }

        // 2. Successful verification simulation
        var refNumber = $"REF-{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
        var maskedCard = "6037-99**-****-4321";
        var cardHolder = "Test Customer";

        var response = new ProviderPaymentVerificationResponse(
            IsSuccess: true,
            ReferenceNumber: refNumber,
            MaskedCardNumber: maskedCard,
            CardHolderName: cardHolder,
            ProviderTransactionId: request.ProviderTransactionId ?? $"TRX-{Guid.NewGuid():N}",
            ErrorMessage: null,
            RawResponse: $"{{ \"status\": \"SUCCESS\", \"ref\": \"{refNumber}\", \"amount\": {request.ExpectedAmount} }}");

        return Task.FromResult(Result.Success(response));
    }

    public Task<Result<ProviderPaymentRefundResponse>> RefundPaymentAsync(
        ProviderPaymentRefundRequest request,
        CancellationToken cancellationToken = default)
    {
        var refundRef = $"RFND-{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";

        var response = new ProviderPaymentRefundResponse(
            IsSuccess: true,
            RefundReferenceNumber: refundRef,
            ErrorMessage: null);

        return Task.FromResult(Result.Success(response));
    }
}

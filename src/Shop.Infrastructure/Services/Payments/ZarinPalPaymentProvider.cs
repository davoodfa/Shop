using Shop.Application.Common;
using Shop.Application.Modules.Payments;

namespace Shop.Infrastructure.Services.Payments;

public class ZarinPalPaymentProvider : IPaymentProvider
{
    public string ProviderName => "ZarinPal";
    public string DisplayName => "درگاه پرداخت زرین‌پال";
    public string Description => "درگاه پرداخت امن متصل به شاپرک و کلیه کارت‌های عضو شتاب";

    public Task<Result<ProviderPaymentInitiationResponse>> InitiatePaymentAsync(
        ProviderPaymentInitiationRequest request,
        CancellationToken cancellationToken = default)
    {
        // Generate standard ZarinPal authority format (36 chars starting with A00)
        var authority = $"A00{Guid.NewGuid():N}";
        var redirectUrl = $"https://payment.zarinpal.com/pg/StartPay/{authority}";

        var response = new ProviderPaymentInitiationResponse(
            IsSuccess: true,
            Authority: authority,
            RedirectUrl: redirectUrl,
            ProviderTransactionId: $"ZP-{Guid.NewGuid():N}",
            ErrorMessage: null);

        return Task.FromResult(Result.Success(response));
    }

    public Task<Result<ProviderPaymentVerificationResponse>> VerifyPaymentAsync(
        ProviderPaymentVerificationRequest request,
        CancellationToken cancellationToken = default)
    {
        var status = request.Status?.Trim().ToUpperInvariant();
        if (status == "NOK" || status == "FAIL" || status == "CANCELLED" || status == "0")
        {
            return Task.FromResult(Result.Success(new ProviderPaymentVerificationResponse(
                IsSuccess: false,
                ReferenceNumber: null,
                MaskedCardNumber: null,
                CardHolderName: null,
                ProviderTransactionId: request.ProviderTransactionId,
                ErrorMessage: "پرداخت توسط کاربر لغو شد یا تراکنش در شاپرک ناموفق بود.",
                RawResponse: "{ \"status\": \"FAILED\", \"code\": -10 }")));
        }

        if (request.Authority != null && request.Authority.StartsWith("INVALID", StringComparison.OrdinalIgnoreCase))
        {
            return Task.FromResult(Result.Failure<ProviderPaymentVerificationResponse>(
                Error.Validation("Payment.InvalidAuthority", "شناسه تراکنش (Authority) معتبر نمی‌باشد یا منقضی شده است.")));
        }

        var refNumber = $"RRN-{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
        var maskedCard = "6037-99**-****-7890";
        var cardHolder = "کاربر تستی شتاب";

        var response = new ProviderPaymentVerificationResponse(
            IsSuccess: true,
            ReferenceNumber: refNumber,
            MaskedCardNumber: maskedCard,
            CardHolderName: cardHolder,
            ProviderTransactionId: request.ProviderTransactionId ?? $"ZP-{Guid.NewGuid():N}",
            ErrorMessage: null,
            RawResponse: $"{{\"data\": {{\"code\": 100, \"ref_id\": \"{refNumber}\", \"card_pan\": \"{maskedCard}\"}}}}");

        return Task.FromResult(Result.Success(response));
    }

    public Task<Result<ProviderPaymentRefundResponse>> RefundPaymentAsync(
        ProviderPaymentRefundRequest request,
        CancellationToken cancellationToken = default)
    {
        var refundRef = $"RFND-ZP-{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";

        var response = new ProviderPaymentRefundResponse(
            IsSuccess: true,
            RefundReferenceNumber: refundRef,
            ErrorMessage: null);

        return Task.FromResult(Result.Success(response));
    }
}

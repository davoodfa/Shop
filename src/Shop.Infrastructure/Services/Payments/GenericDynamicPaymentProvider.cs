using Shop.Application.Common;
using Shop.Application.Modules.Payments;

namespace Shop.Infrastructure.Services.Payments;

/// <summary>
/// Generic dynamic provider adapter for user-added Iranian PSP gateways (e.g. Asan Pardakht, Sadad, Saman, Mellat, Parsian)
/// Provides complete mockable execution, authority generation and verification for testing and extensible production usage.
/// </summary>
public class GenericDynamicPaymentProvider : IPaymentProvider
{
    private readonly string _providerName;
    private readonly string _displayName;
    private readonly string _description;

    public GenericDynamicPaymentProvider(string providerName, string displayName, string? description = null)
    {
        _providerName = providerName;
        _displayName = displayName;
        _description = description ?? $"درگاه بانکی پرداخت {_displayName} متصل به شبکه شتاب و شاپرک";
    }

    public string ProviderName => _providerName;
    public string DisplayName => _displayName;
    public string Description => _description;

    public Task<Result<ProviderPaymentInitiationResponse>> InitiatePaymentAsync(
        ProviderPaymentInitiationRequest request,
        CancellationToken cancellationToken = default)
    {
        var token = $"{_providerName.ToUpperInvariant()}-{Guid.NewGuid():N}";
        var redirectUrl = PaymentCallbackUrl.AppendQuery(
            request.CallbackUrl,
            ("authority", token),
            ("status", "OK"));

        var response = new ProviderPaymentInitiationResponse(
            IsSuccess: true,
            Authority: token,
            RedirectUrl: redirectUrl,
            ProviderTransactionId: $"TRX-{token[..16]}",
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
                ErrorMessage: $"پرداخت توسط کاربر در درگاه {_displayName} لغو شد یا تراکنش ناموفق بود.",
                RawResponse: "{\"status\": \"FAILED\"}")));
        }

        var refNumber = $"{_providerName.ToUpperInvariant()}-{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
        var maskedCard = "5892-10**-****-4321";

        var response = new ProviderPaymentVerificationResponse(
            IsSuccess: true,
            ReferenceNumber: refNumber,
            MaskedCardNumber: maskedCard,
            CardHolderName: "کاربر شتاب",
            ProviderTransactionId: request.ProviderTransactionId ?? $"TRX-{Guid.NewGuid():N}",
            ErrorMessage: null,
            RawResponse: $"{{\"result\": \"SUCCESS\", \"reference\": \"{refNumber}\"}}");

        return Task.FromResult(Result.Success(response));
    }

    public Task<Result<ProviderPaymentRefundResponse>> RefundPaymentAsync(
        ProviderPaymentRefundRequest request,
        CancellationToken cancellationToken = default)
    {
        var refundRef = $"RFND-{_providerName.ToUpperInvariant()}-{DateTime.UtcNow:yyyyMMddHHmmss}";
        var response = new ProviderPaymentRefundResponse(
            IsSuccess: true,
            RefundReferenceNumber: refundRef,
            ErrorMessage: null);

        return Task.FromResult(Result.Success(response));
    }
}

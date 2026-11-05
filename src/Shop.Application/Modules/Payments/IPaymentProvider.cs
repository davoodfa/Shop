using Shop.Application.Common;

namespace Shop.Application.Modules.Payments;

public record ProviderPaymentInitiationRequest(
    Guid PaymentId,
    string TrackingNumber,
    string OrderNumber,
    decimal Amount,
    string Currency,
    string CustomerEmail,
    string? CustomerPhone,
    string CallbackUrl,
    string Description);

public record ProviderPaymentInitiationResponse(
    bool IsSuccess,
    string? Authority,
    string? RedirectUrl,
    string? ProviderTransactionId,
    string? ErrorMessage);

public record ProviderPaymentVerificationRequest(
    Guid PaymentId,
    string TrackingNumber,
    decimal ExpectedAmount,
    string Currency,
    string? Authority,
    string? ProviderTransactionId,
    string? Status,
    IReadOnlyDictionary<string, string>? CallbackParameters);

public record ProviderPaymentVerificationResponse(
    bool IsSuccess,
    string? ReferenceNumber,
    string? MaskedCardNumber,
    string? CardHolderName,
    string? ProviderTransactionId,
    string? ErrorMessage,
    string? RawResponse);

public record ProviderPaymentRefundRequest(
    Guid PaymentId,
    string TrackingNumber,
    decimal RefundAmount,
    string Currency,
    string? ReferenceNumber,
    string Reason);

public record ProviderPaymentRefundResponse(
    bool IsSuccess,
    string? RefundReferenceNumber,
    string? ErrorMessage);

public interface IPaymentProvider
{
    string ProviderName { get; }
    string DisplayName { get; }
    string Description { get; }

    Task<Result<ProviderPaymentInitiationResponse>> InitiatePaymentAsync(ProviderPaymentInitiationRequest request, CancellationToken cancellationToken = default);
    Task<Result<ProviderPaymentVerificationResponse>> VerifyPaymentAsync(ProviderPaymentVerificationRequest request, CancellationToken cancellationToken = default);
    Task<Result<ProviderPaymentRefundResponse>> RefundPaymentAsync(ProviderPaymentRefundRequest request, CancellationToken cancellationToken = default);
}

public interface IPaymentProviderFactory
{
    Result<IPaymentProvider> GetProvider(string providerName);
    IReadOnlyList<PaymentProviderDto> GetAvailableProviders();
}

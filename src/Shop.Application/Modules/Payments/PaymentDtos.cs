using Shop.Domain.Modules.Payments;

namespace Shop.Application.Modules.Payments;

public record PaymentDto(
    Guid Id,
    Guid OrderId,
    string OrderNumber,
    decimal Amount,
    decimal AmountRefunded,
    string Currency,
    PaymentStatus Status,
    string ProviderName,
    string TrackingNumber,
    string? ReferenceNumber,
    string? AuthorityToken,
    string? MaskedCardNumber,
    string? CardHolderName,
    string? FailureReason,
    DateTime? PaidAtUtc,
    DateTime CreatedAtUtc,
    IReadOnlyList<PaymentAttemptDto> Attempts,
    IReadOnlyList<PaymentTransactionDto> Transactions);

public record PaymentSummaryDto(
    Guid Id,
    Guid OrderId,
    string OrderNumber,
    decimal Amount,
    decimal AmountRefunded,
    string Currency,
    PaymentStatus Status,
    string ProviderName,
    string TrackingNumber,
    string? ReferenceNumber,
    DateTime? PaidAtUtc,
    DateTime CreatedAtUtc);

public record PaymentAttemptDto(
    Guid Id,
    int AttemptNumber,
    string ProviderName,
    string? Authority,
    string? RedirectUrl,
    decimal Amount,
    PaymentStatus Status,
    string? FailureReason,
    DateTime CreatedAtUtc,
    DateTime? CompletedAtUtc);

public record PaymentTransactionDto(
    Guid Id,
    PaymentTransactionType Type,
    PaymentTransactionStatus Status,
    decimal Amount,
    string? ProviderTransactionId,
    string? ReferenceNumber,
    string? ErrorMessage,
    DateTime CreatedAtUtc);

public record InitiatePaymentRequestDto(
    string ProviderName = "Fake",
    string? CallbackUrl = null);

public record PaymentInitiationResponseDto(
    Guid PaymentId,
    string TrackingNumber,
    string ProviderName,
    string? Authority,
    string? RedirectUrl)
{
    public string? PaymentUrl => RedirectUrl;
}

public record PaymentCallbackRequestDto(
    string? Authority,
    string? Status,
    string? ReferenceId,
    IReadOnlyDictionary<string, string>? AdditionalData = null);

public record PaymentVerificationResponseDto(
    bool IsSuccess,
    Guid PaymentId,
    string TrackingNumber,
    PaymentStatus Status,
    string OrderNumber,
    Guid OrderId,
    string? ReferenceNumber,
    string? MaskedCardNumber,
    string? ErrorMessage,
    decimal Amount = 0,
    string? GatewayName = null,
    string? GatewayDisplayName = null);

public record RefundPaymentRequestDto(
    decimal Amount,
    string Reason);

public record PaymentRefundResponseDto(
    bool IsSuccess,
    decimal RefundedAmount,
    string? RefundReferenceNumber,
    string? ErrorMessage);

public record PaymentProviderDto(
    string Name,
    string DisplayName,
    string Description,
    bool IsActive,
    bool IsSandbox = false);

public record PaymentGatewayDto(
    Guid Id,
    string Name,
    string DisplayName,
    string Description,
    string ProviderType,
    string MerchantId,
    string? ApiKey,
    string? TerminalId,
    string? Username,
    string? Password,
    string? BaseUrl,
    string? AdditionalSettingsJson,
    bool IsSandbox,
    bool IsActive,
    bool IsDefault,
    int DisplayOrder,
    DateTime CreatedAtUtc);

public record CreatePaymentGatewayDto(
    string Name,
    string DisplayName,
    string ProviderType,
    string MerchantId,
    string? Description = null,
    string? ApiKey = null,
    string? TerminalId = null,
    string? Username = null,
    string? Password = null,
    string? BaseUrl = null,
    string? AdditionalSettingsJson = null,
    bool IsSandbox = false,
    bool IsActive = true,
    bool IsDefault = false,
    int DisplayOrder = 0);

public record UpdatePaymentGatewayDto(
    string DisplayName,
    string ProviderType,
    string MerchantId,
    string? Description = null,
    string? ApiKey = null,
    string? TerminalId = null,
    string? Username = null,
    string? Password = null,
    string? BaseUrl = null,
    string? AdditionalSettingsJson = null,
    bool IsSandbox = false,
    bool IsActive = true,
    bool IsDefault = false,
    int DisplayOrder = 0);


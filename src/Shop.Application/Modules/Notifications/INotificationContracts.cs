using Shop.Domain.Modules.Notifications;

namespace Shop.Application.Modules.Notifications;

public record SmsSendRequest(
    string Recipient,
    string Message,
    string? LineNumber = null,
    IReadOnlyDictionary<string, string>? Metadata = null);

public record SmsParameter(
    string Name,
    string Value);

public record SmsVerifyRequest(
    string Mobile,
    int TemplateId,
    IReadOnlyList<SmsParameter> Parameters,
    string? LineNumber = null);

public record SmsSendResult(
    bool IsSuccess,
    string? MessageId = null,
    decimal? Cost = null,
    string? ErrorMessage = null,
    string? ErrorCode = null,
    bool IsTransientError = false,
    string? RawResponse = null)
{
    public static SmsSendResult Success(string? messageId, decimal? cost = null, string? rawResponse = null) =>
        new(true, MessageId: messageId, Cost: cost, RawResponse: rawResponse);

    public static SmsSendResult Failed(string errorMessage, string? errorCode = null, bool isTransient = false, string? rawResponse = null) =>
        new(false, ErrorMessage: errorMessage, ErrorCode: errorCode, IsTransientError: isTransient, RawResponse: rawResponse);
}

public record SmsProviderHealthResult(
    bool IsHealthy,
    decimal? Balance = null,
    string? Message = null,
    long LatencyMs = 0)
{
    public static SmsProviderHealthResult Healthy(decimal? balance, string? message = null, long latencyMs = 0) =>
        new(true, balance, message ?? "ارتباط با سرور پیامک با موفقیت برقرار شد.", latencyMs);

    public static SmsProviderHealthResult Unhealthy(string message, long latencyMs = 0) =>
        new(false, null, message, latencyMs);
}

public interface ISmsProvider
{
    string ProviderName { get; }
    Task<bool> SendSmsAsync(string phoneNumber, string message, CancellationToken cancellationToken = default);
    Task<SmsSendResult> SendAsync(SmsSendRequest request, CancellationToken cancellationToken = default);
    Task<SmsSendResult> SendVerifyAsync(SmsVerifyRequest request, CancellationToken cancellationToken = default);
    Task<SmsProviderHealthResult> CheckHealthAsync(CancellationToken cancellationToken = default);
}

public interface ISmsProviderFactory
{
    Task<ISmsProvider> GetActiveProviderAsync(CancellationToken cancellationToken = default);
    ISmsProvider? GetProvider(string providerName);
    IReadOnlyList<string> GetAvailableProviderNames();
}

public interface IEmailSenderService
{
    Task<bool> SendEmailAsync(string toEmail, string subject, string htmlBody, CancellationToken cancellationToken = default);
}

public interface INotificationService
{
    Task<bool> SendNotificationAsync(
        string notificationType,
        string recipient,
        NotificationChannel channel,
        IReadOnlyDictionary<string, string> tokens,
        string language = "fa",
        CancellationToken cancellationToken = default);

    Task<Guid> EnqueueNotificationAsync(
        string notificationType,
        string recipient,
        NotificationChannel channel,
        IReadOnlyDictionary<string, string> tokens,
        string language = "fa",
        Guid? orderId = null,
        string? idempotencyKey = null,
        CancellationToken cancellationToken = default);

    Task<bool> ProcessPendingNotificationAsync(
        Guid logId,
        CancellationToken cancellationToken = default);
}

public record SmsSettingsDto(
    string ProviderName,
    bool IsEnabled,
    bool IsConfigured,
    string? ApiKeyMasked,
    string? LineNumber,
    string BaseUrl,
    int TimeoutSeconds,
    bool IsSandbox,
    int DailyLimit,
    int OtpCooldownSeconds,
    DateTime? LastTestedAtUtc,
    bool? LastTestSuccess,
    string? LastTestMessage,
    DateTime? LastSentAtUtc,
    string? LastSentStatus);

public record UpdateSmsSettingsDto(
    string ProviderName,
    bool IsEnabled,
    string? ApiKey,
    string? LineNumber,
    string BaseUrl,
    int TimeoutSeconds,
    bool IsSandbox,
    int DailyLimit,
    int OtpCooldownSeconds);

public record NotificationLogSummaryDto(
    Guid Id,
    string Recipient,
    string Channel,
    string NotificationType,
    string? Provider,
    string? MessageId,
    string Status,
    bool IsSuccess,
    string? ErrorMessage,
    DateTime SentAtUtc,
    Guid? OrderId,
    decimal? Cost,
    int RetryCount);

public record SmsOverviewDto(
    bool IsServiceEnabled,
    string ActiveProvider,
    int TodayTotalSent,
    int TodaySuccessful,
    int TodayFailed,
    int PendingQueueCount,
    IReadOnlyList<NotificationLogSummaryDto> RecentLogs,
    IReadOnlyList<NotificationLogSummaryDto> RecentErrors,
    SmsProviderHealthResult? LastHealthCheck);

public interface ISmsConfigurationService
{
    Task<SmsSettingsDto> GetSettingsAsync(CancellationToken cancellationToken = default);
    Task<SmsSettingsDto> UpdateSettingsAsync(UpdateSmsSettingsDto dto, string? modifiedBy = null, CancellationToken cancellationToken = default);
    Task<SmsProviderHealthResult> TestConnectionAsync(CancellationToken cancellationToken = default);
    Task<SmsSendResult> SendTestSmsAsync(string recipient, string? message = null, CancellationToken cancellationToken = default);
    Task<SmsOverviewDto> GetOverviewAsync(CancellationToken cancellationToken = default);
}

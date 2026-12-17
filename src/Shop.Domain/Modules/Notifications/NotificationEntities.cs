using Shop.Domain.Common;

namespace Shop.Domain.Modules.Notifications;

public enum NotificationChannel
{
    Sms = 1,
    Email = 2
}

public enum NotificationStatus
{
    Pending = 1,
    Processing = 2,
    Submitted = 3,
    Delivered = 4,
    Failed = 5,
    Unknown = 6
}

public class NotificationTemplate : Entity<Guid>, ISoftDeletable
{
    public string Type { get; private set; } = string.Empty; // CustomerOtp, OrderCreated, PaymentSucceeded, PaymentFailed, OrderPreparing, OrderShipped, OrderDelivered
    public NotificationChannel Channel { get; private set; } = NotificationChannel.Sms;
    public string? SubjectTemplate { get; private set; }
    public string BodyTemplate { get; private set; } = string.Empty;
    public string Language { get; private set; } = "fa";
    public bool IsActive { get; private set; } = true;

    // SMS.ir & Multi-provider extensions
    public string? Provider { get; private set; } = "SmsIr";
    public int? ExternalTemplateId { get; private set; }
    public string? Description { get; private set; }
    public string? ExpectedParameters { get; private set; }
    public string SendType { get; private set; } = "Verify"; // Verify or Normal

    public DateTime CreatedAtUtc { get; private set; } = DateTime.UtcNow;
    public DateTime? UpdatedAtUtc { get; private set; }

    // Soft delete
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAtUtc { get; set; }
    public string? DeletedBy { get; set; }

    private NotificationTemplate() { }

    public static NotificationTemplate Create(
        string type,
        NotificationChannel channel,
        string? subjectTemplate,
        string bodyTemplate,
        string language = "fa",
        bool isActive = true,
        string? provider = "SmsIr",
        int? externalTemplateId = null,
        string? description = null,
        string? expectedParameters = null,
        string sendType = "Verify")
    {
        return new NotificationTemplate
        {
            Id = Guid.NewGuid(),
            Type = type.Trim(),
            Channel = channel,
            SubjectTemplate = subjectTemplate?.Trim(),
            BodyTemplate = bodyTemplate.Trim(),
            Language = string.IsNullOrWhiteSpace(language) ? "fa" : language.Trim().ToLowerInvariant(),
            IsActive = isActive,
            Provider = string.IsNullOrWhiteSpace(provider) ? "SmsIr" : provider.Trim(),
            ExternalTemplateId = externalTemplateId,
            Description = description?.Trim(),
            ExpectedParameters = expectedParameters?.Trim(),
            SendType = string.IsNullOrWhiteSpace(sendType) ? "Verify" : sendType.Trim(),
            CreatedAtUtc = DateTime.UtcNow
        };
    }

    public void Update(
        string? subjectTemplate,
        string bodyTemplate,
        bool isActive,
        string language,
        string? provider = null,
        int? externalTemplateId = null,
        string? description = null,
        string? expectedParameters = null,
        string? sendType = null)
    {
        SubjectTemplate = subjectTemplate?.Trim();
        BodyTemplate = bodyTemplate.Trim();
        IsActive = isActive;
        Language = string.IsNullOrWhiteSpace(language) ? "fa" : language.Trim().ToLowerInvariant();
        if (provider != null) Provider = provider.Trim();
        ExternalTemplateId = externalTemplateId;
        if (description != null) Description = description.Trim();
        if (expectedParameters != null) ExpectedParameters = expectedParameters.Trim();
        if (sendType != null) SendType = sendType.Trim();
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public (string? Subject, string Body) Render(IReadOnlyDictionary<string, string> tokens)
    {
        var subject = SubjectTemplate;
        var body = BodyTemplate;

        foreach (var (key, value) in tokens)
        {
            var placeholder = "{" + key + "}";
            if (subject != null)
            {
                subject = subject.Replace(placeholder, value ?? string.Empty);
            }
            body = body.Replace(placeholder, value ?? string.Empty);
        }

        return (subject, body);
    }
}

public class NotificationLog : Entity<Guid>
{
    public string Recipient { get; private set; } = string.Empty;
    public NotificationChannel Channel { get; private set; }
    public string NotificationType { get; private set; } = string.Empty;
    public string? Subject { get; private set; }
    public string Content { get; private set; } = string.Empty;
    public bool IsSuccess { get; private set; }
    public string? ErrorMessage { get; private set; }
    public DateTime SentAtUtc { get; private set; } = DateTime.UtcNow;

    // Advanced audit, tracking & provider details
    public string? Provider { get; private set; }
    public string? MessageId { get; private set; }
    public NotificationStatus Status { get; private set; } = NotificationStatus.Pending;
    public int RetryCount { get; private set; } = 0;
    public decimal? Cost { get; private set; }
    public Guid? OrderId { get; private set; }
    public string? IdempotencyKey { get; private set; }
    public string? PayloadJson { get; private set; }
    public DateTime RequestedAtUtc { get; private set; } = DateTime.UtcNow;

    private NotificationLog() { }

    public static NotificationLog Create(
        string recipient,
        NotificationChannel channel,
        string notificationType,
        string? subject,
        string content,
        bool isSuccess,
        string? errorMessage = null,
        string? provider = null,
        string? messageId = null,
        NotificationStatus status = NotificationStatus.Submitted,
        int retryCount = 0,
        decimal? cost = null,
        Guid? orderId = null,
        string? idempotencyKey = null,
        string? payloadJson = null)
    {
        return new NotificationLog
        {
            Id = Guid.NewGuid(),
            Recipient = recipient.Trim(),
            Channel = channel,
            NotificationType = notificationType.Trim(),
            Subject = subject?.Trim(),
            Content = content.Trim(),
            IsSuccess = isSuccess,
            ErrorMessage = errorMessage?.Trim(),
            SentAtUtc = DateTime.UtcNow,
            RequestedAtUtc = DateTime.UtcNow,
            Provider = provider?.Trim(),
            MessageId = messageId?.Trim(),
            Status = status,
            RetryCount = retryCount,
            Cost = cost,
            OrderId = orderId,
            IdempotencyKey = idempotencyKey?.Trim(),
            PayloadJson = payloadJson
        };
    }

    public void MarkAsProcessing()
    {
        Status = NotificationStatus.Processing;
    }

    public void MarkAsSubmitted(string? messageId, decimal? cost, string? provider = null)
    {
        IsSuccess = true;
        Status = NotificationStatus.Submitted;
        ErrorMessage = null;
        if (!string.IsNullOrWhiteSpace(messageId)) MessageId = messageId;
        if (cost.HasValue) Cost = cost;
        if (!string.IsNullOrWhiteSpace(provider)) Provider = provider;
        SentAtUtc = DateTime.UtcNow;
    }

    public void MarkAsDelivered()
    {
        Status = NotificationStatus.Delivered;
    }

    public void MarkAsFailed(string errorMessage, bool canRetry = false)
    {
        IsSuccess = false;
        Status = NotificationStatus.Failed;
        ErrorMessage = errorMessage?.Trim();
        SentAtUtc = DateTime.UtcNow;
    }

    public void IncrementRetry()
    {
        RetryCount++;
    }
}

public class SmsConfiguration : AggregateRoot<Guid>, IAuditableEntity
{
    public string ProviderName { get; private set; } = "SmsIr";
    public bool IsEnabled { get; private set; } = false;
    public string? ApiKey { get; private set; }
    public string? LineNumber { get; private set; }
    public string BaseUrl { get; private set; } = "https://api.sms.ir/v1";
    public int TimeoutSeconds { get; private set; } = 15;
    public bool IsSandbox { get; private set; } = false;
    public int DailyLimit { get; private set; } = 1000;
    public int OtpCooldownSeconds { get; private set; } = 120;
    public DateTime? LastTestedAtUtc { get; private set; }
    public bool? LastTestSuccess { get; private set; }
    public string? LastTestMessage { get; private set; }
    public DateTime? LastSentAtUtc { get; private set; }
    public string? LastSentStatus { get; private set; }

    // Auditing
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public string? CreatedBy { get; set; }
    public DateTime? LastModifiedAtUtc { get; set; }
    public string? LastModifiedBy { get; set; }

    private SmsConfiguration() { }

    public static SmsConfiguration CreateDefault()
    {
        return new SmsConfiguration
        {
            Id = Guid.NewGuid(),
            ProviderName = "SmsIr",
            IsEnabled = false,
            BaseUrl = "https://api.sms.ir/v1",
            TimeoutSeconds = 15,
            IsSandbox = false,
            DailyLimit = 1000,
            OtpCooldownSeconds = 120,
            CreatedAtUtc = DateTime.UtcNow
        };
    }

    public void UpdateSettings(
        string providerName,
        bool isEnabled,
        string? apiKey,
        string? lineNumber,
        string baseUrl,
        int timeoutSeconds,
        bool isSandbox,
        int dailyLimit,
        int otpCooldownSeconds,
        string? modifiedBy = null)
    {
        ProviderName = string.IsNullOrWhiteSpace(providerName) ? "SmsIr" : providerName.Trim();
        IsEnabled = isEnabled;
        if (!string.IsNullOrWhiteSpace(apiKey))
        {
            ApiKey = apiKey.Trim();
        }
        LineNumber = string.IsNullOrWhiteSpace(lineNumber) ? null : lineNumber.Trim();
        BaseUrl = string.IsNullOrWhiteSpace(baseUrl) ? "https://api.sms.ir/v1" : baseUrl.Trim().TrimEnd('/');
        TimeoutSeconds = Math.Clamp(timeoutSeconds, 5, 120);
        IsSandbox = isSandbox;
        DailyLimit = Math.Max(10, dailyLimit);
        OtpCooldownSeconds = Math.Clamp(otpCooldownSeconds, 30, 600);
        LastModifiedAtUtc = DateTime.UtcNow;
        LastModifiedBy = modifiedBy;
    }

    public void RecordTestResult(bool isSuccess, string message)
    {
        LastTestedAtUtc = DateTime.UtcNow;
        LastTestSuccess = isSuccess;
        LastTestMessage = message;
    }

    public void RecordSendResult(bool isSuccess, string status)
    {
        LastSentAtUtc = DateTime.UtcNow;
        LastSentStatus = status;
    }

    public string? GetMaskedApiKey()
    {
        if (string.IsNullOrWhiteSpace(ApiKey)) return null;
        if (ApiKey.Length <= 8) return "••••••••";
        return $"{ApiKey[..4]}••••••••{ApiKey[^4..]}";
    }
}

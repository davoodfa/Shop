using Shop.Domain.Common;

namespace Shop.Domain.Modules.Notifications;

public enum NotificationChannel
{
    Sms = 1,
    Email = 2
}

public class NotificationTemplate : Entity<Guid>, ISoftDeletable
{
    public string Type { get; private set; } = string.Empty; // OrderPlaced, OrderPaid, OrderShipped, PaymentFailed, WelcomeCustomer
    public NotificationChannel Channel { get; private set; } = NotificationChannel.Sms;
    public string? SubjectTemplate { get; private set; }
    public string BodyTemplate { get; private set; } = string.Empty;
    public string Language { get; private set; } = "fa";
    public bool IsActive { get; private set; } = true;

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
        bool isActive = true)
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
            CreatedAtUtc = DateTime.UtcNow
        };
    }

    public void Update(string? subjectTemplate, string bodyTemplate, bool isActive, string language)
    {
        SubjectTemplate = subjectTemplate?.Trim();
        BodyTemplate = bodyTemplate.Trim();
        IsActive = isActive;
        Language = string.IsNullOrWhiteSpace(language) ? "fa" : language.Trim().ToLowerInvariant();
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

    private NotificationLog() { }

    public static NotificationLog Create(
        string recipient,
        NotificationChannel channel,
        string notificationType,
        string? subject,
        string content,
        bool isSuccess,
        string? errorMessage = null)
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
            SentAtUtc = DateTime.UtcNow
        };
    }
}

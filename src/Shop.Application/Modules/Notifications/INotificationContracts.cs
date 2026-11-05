using Shop.Domain.Modules.Notifications;

namespace Shop.Application.Modules.Notifications;

public interface ISmsProvider
{
    string ProviderName { get; }
    Task<bool> SendSmsAsync(string phoneNumber, string message, CancellationToken cancellationToken = default);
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
}

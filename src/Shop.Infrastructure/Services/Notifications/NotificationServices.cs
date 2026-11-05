using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Shop.Application.Modules.Notifications;
using Shop.Domain.Modules.Notifications;
using Shop.Infrastructure.Persistence;

namespace Shop.Infrastructure.Services.Notifications;

public class MockSmsProvider : ISmsProvider
{
    private readonly ILogger<MockSmsProvider> _logger;
    private static readonly List<(string Phone, string Message, DateTime SentAt)> _sentMessages = new();

    public string ProviderName => "MockSmsProvider";

    public MockSmsProvider(ILogger<MockSmsProvider> logger)
    {
        _logger = logger;
    }

    public Task<bool> SendSmsAsync(string phoneNumber, string message, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("[SMS PROVIDER] Sent to {Phone}: {Message}", phoneNumber, message);
        lock (_sentMessages)
        {
            _sentMessages.Add((phoneNumber, message, DateTime.UtcNow));
        }
        return Task.FromResult(true);
    }

    public static IReadOnlyList<(string Phone, string Message, DateTime SentAt)> GetSentMessages()
    {
        lock (_sentMessages)
        {
            return _sentMessages.ToList();
        }
    }
}

public class MockEmailSenderService : IEmailSenderService
{
    private readonly ILogger<MockEmailSenderService> _logger;
    private static readonly List<(string Email, string Subject, string Body, DateTime SentAt)> _sentEmails = new();

    public MockEmailSenderService(ILogger<MockEmailSenderService> logger)
    {
        _logger = logger;
    }

    public Task<bool> SendEmailAsync(string toEmail, string subject, string htmlBody, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("[EMAIL SERVICE] Sent to {Email} | Subject: {Subject}", toEmail, subject);
        lock (_sentEmails)
        {
            _sentEmails.Add((toEmail, subject, htmlBody, DateTime.UtcNow));
        }
        return Task.FromResult(true);
    }

    public static IReadOnlyList<(string Email, string Subject, string Body, DateTime SentAt)> GetSentEmails()
    {
        lock (_sentEmails)
        {
            return _sentEmails.ToList();
        }
    }
}

public class NotificationService : INotificationService
{
    private readonly ShopDbContext _context;
    private readonly ISmsProvider _smsProvider;
    private readonly IEmailSenderService _emailService;
    private readonly ILogger<NotificationService> _logger;

    public NotificationService(
        ShopDbContext context,
        ISmsProvider smsProvider,
        IEmailSenderService emailService,
        ILogger<NotificationService> logger)
    {
        _context = context;
        _smsProvider = smsProvider;
        _emailService = emailService;
        _logger = logger;
    }

    public async Task<bool> SendNotificationAsync(
        string notificationType,
        string recipient,
        NotificationChannel channel,
        IReadOnlyDictionary<string, string> tokens,
        string language = "fa",
        CancellationToken cancellationToken = default)
    {
        var targetLang = string.IsNullOrWhiteSpace(language) ? "fa" : language.Trim().ToLowerInvariant();

        // 1. Find template
        var template = await _context.NotificationTemplates
            .AsNoTracking()
            .Where(t => t.Type == notificationType && t.Channel == channel && t.Language == targetLang && t.IsActive)
            .FirstOrDefaultAsync(cancellationToken);

        string? subject = null;
        string body;

        if (template != null)
        {
            var rendered = template.Render(tokens);
            subject = rendered.Subject;
            body = rendered.Body;
        }
        else
        {
            // Default fallback
            subject = $"اعلان فروشگاه: {notificationType}";
            body = $"پیام مربوط به {notificationType} برای شما ثبت گردید.";
            if (tokens.TryGetValue("OrderNumber", out var ord))
            {
                body += $" شماره سفارش: {ord}";
            }
        }

        bool isSuccess = false;
        string? errorMessage = null;

        try
        {
            if (channel == NotificationChannel.Sms)
            {
                isSuccess = await _smsProvider.SendSmsAsync(recipient, body, cancellationToken);
            }
            else
            {
                isSuccess = await _emailService.SendEmailAsync(recipient, subject ?? "اعلان فروشگاه", body, cancellationToken);
            }
        }
        catch (Exception ex)
        {
            isSuccess = false;
            errorMessage = ex.Message;
            _logger.LogError(ex, "Failed to dispatch notification to {Recipient}", recipient);
        }

        // Write log
        try
        {
            var log = NotificationLog.Create(recipient, channel, notificationType, subject, body, isSuccess, errorMessage);
            await _context.NotificationLogs.AddAsync(log, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to persist notification audit log.");
        }

        return isSuccess;
    }
}

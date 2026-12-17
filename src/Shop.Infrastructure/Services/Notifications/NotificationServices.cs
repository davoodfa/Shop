using System.Text.Json;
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
        _logger.LogInformation("[MOCK SMS] Sent to {Phone}: {Message}", phoneNumber, message);
        lock (_sentMessages)
        {
            _sentMessages.Add((phoneNumber, message, DateTime.UtcNow));
        }
        return Task.FromResult(true);
    }

    public Task<SmsSendResult> SendAsync(SmsSendRequest request, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("[MOCK SMS] Bulk/Normal Sent to {Phone}: {Message}", request.Recipient, request.Message);
        lock (_sentMessages)
        {
            _sentMessages.Add((request.Recipient, request.Message, DateTime.UtcNow));
        }
        return Task.FromResult(SmsSendResult.Success($"MOCK-{Guid.NewGuid():N}", cost: 1.0m, rawResponse: "{\"status\":1,\"mock\":true}"));
    }

    public Task<SmsSendResult> SendVerifyAsync(SmsVerifyRequest request, CancellationToken cancellationToken = default)
    {
        var paramStr = string.Join(", ", request.Parameters.Select(p => $"{p.Name}={p.Value}"));
        _logger.LogInformation("[MOCK SMS] Verify Sent to {Phone} | Template {TemplateId} | Params: {Params}", request.Mobile, request.TemplateId, paramStr);
        lock (_sentMessages)
        {
            _sentMessages.Add((request.Mobile, $"[Template {request.TemplateId}] {paramStr}", DateTime.UtcNow));
        }
        return Task.FromResult(SmsSendResult.Success($"MOCK-VERIFY-{Guid.NewGuid():N}", cost: 1.0m, rawResponse: "{\"status\":1,\"mock\":true}"));
    }

    public Task<SmsProviderHealthResult> CheckHealthAsync(CancellationToken cancellationToken = default)
    {
        return Task.FromResult(SmsProviderHealthResult.Healthy(999999m, "ارائه‌دهنده آزمایشی در دسترس و فعال است.", latencyMs: 2));
    }

    public static IReadOnlyList<(string Phone, string Message, DateTime SentAt)> GetSentMessages()
    {
        lock (_sentMessages)
        {
            return _sentMessages.ToList();
        }
    }

    public static void ClearSentMessages()
    {
        lock (_sentMessages)
        {
            _sentMessages.Clear();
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
    private readonly ISmsProviderFactory _smsProviderFactory;
    private readonly IEmailSenderService _emailService;
    private readonly INotificationBackgroundDispatcher _backgroundDispatcher;
    private readonly ILogger<NotificationService> _logger;

    public NotificationService(
        ShopDbContext context,
        ISmsProviderFactory smsProviderFactory,
        IEmailSenderService emailService,
        INotificationBackgroundDispatcher backgroundDispatcher,
        ILogger<NotificationService> logger)
    {
        _context = context;
        _smsProviderFactory = smsProviderFactory;
        _emailService = emailService;
        _backgroundDispatcher = backgroundDispatcher;
        _logger = logger;
    }

    public async Task<Guid> EnqueueNotificationAsync(
        string notificationType,
        string recipient,
        NotificationChannel channel,
        IReadOnlyDictionary<string, string> tokens,
        string language = "fa",
        Guid? orderId = null,
        string? idempotencyKey = null,
        CancellationToken cancellationToken = default)
    {
        // 1. Idempotency Check: Avoid duplicate notifications for same key
        if (!string.IsNullOrWhiteSpace(idempotencyKey))
        {
            var existingLog = await _context.NotificationLogs
                .AsNoTracking()
                .FirstOrDefaultAsync(l => l.IdempotencyKey == idempotencyKey, cancellationToken);

            if (existingLog != null)
            {
                _logger.LogInformation("Notification with idempotency key '{Key}' already exists. Skipping duplicate.", idempotencyKey);
                return existingLog.Id;
            }
        }

        var targetLang = string.IsNullOrWhiteSpace(language) ? "fa" : language.Trim().ToLowerInvariant();

        // 2. Load Template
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
            subject = $"اعلان فروشگاه: {notificationType}";
            body = $"پیام مربوط به {notificationType} برای شما ثبت گردید.";
            if (tokens.TryGetValue("OrderNumber", out var ord))
            {
                body += $" شماره سفارش: {ord}";
            }
        }

        // Mask sensitive data in log content (e.g. OTP raw code)
        var safeContent = body;
        if (notificationType.Equals("CustomerOtp", StringComparison.OrdinalIgnoreCase) && tokens.TryGetValue("Code", out var code))
        {
            safeContent = safeContent.Replace(code, "******");
        }

        // 3. Persist Log record in Pending status
        var payloadJson = tokens != null && tokens.Count > 0 ? JsonSerializer.Serialize(tokens) : null;

        var log = NotificationLog.Create(
            recipient: recipient,
            channel: channel,
            notificationType: notificationType,
            subject: subject,
            content: safeContent,
            isSuccess: false,
            errorMessage: null,
            status: NotificationStatus.Pending,
            orderId: orderId,
            idempotencyKey: idempotencyKey,
            payloadJson: payloadJson);

        await _context.NotificationLogs.AddAsync(log, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        // 4. Dispatch to background queue (Hangfire or Fallback Channel Worker)
        _backgroundDispatcher.Dispatch(log.Id);

        return log.Id;
    }

    public async Task<bool> SendNotificationAsync(
        string notificationType,
        string recipient,
        NotificationChannel channel,
        IReadOnlyDictionary<string, string> tokens,
        string language = "fa",
        CancellationToken cancellationToken = default)
    {
        var logId = await EnqueueNotificationAsync(
            notificationType: notificationType,
            recipient: recipient,
            channel: channel,
            tokens: tokens,
            language: language,
            cancellationToken: cancellationToken);

        return await ProcessPendingNotificationAsync(logId, cancellationToken);
    }

    public async Task<bool> ProcessPendingNotificationAsync(Guid logId, CancellationToken cancellationToken = default)
    {
        var log = await _context.NotificationLogs.FirstOrDefaultAsync(l => l.Id == logId, cancellationToken);
        if (log == null)
        {
            _logger.LogWarning("Notification log {LogId} not found for background processing.", logId);
            return false;
        }

        if (log.Status == NotificationStatus.Submitted || log.Status == NotificationStatus.Delivered)
        {
            // Already finished
            return true;
        }

        log.MarkAsProcessing();
        await _context.SaveChangesAsync(cancellationToken);

        // Load configuration and provider
        var config = await _context.SmsConfigurations.AsNoTracking().FirstOrDefaultAsync(cancellationToken);
        ISmsProvider? smsProvider = null;

        if (log.Channel == NotificationChannel.Sms)
        {
            smsProvider = await _smsProviderFactory.GetActiveProviderAsync(cancellationToken);
            var isMock = smsProvider.ProviderName.Equals("MockSmsProvider", StringComparison.OrdinalIgnoreCase);

            if (!isMock && config != null && !config.IsEnabled && !config.IsSandbox)
            {
                log.MarkAsFailed("سرویس پیامک در تنظیمات سیستم غیرفعال است.");
                await _context.SaveChangesAsync(cancellationToken);
                return false;
            }

            // Check Daily Limit
            if (!isMock && config != null && config.DailyLimit > 0)
            {
                var todayUtc = DateTime.UtcNow.Date;
                var todaySent = await _context.NotificationLogs
                    .CountAsync(l => l.Channel == NotificationChannel.Sms && l.SentAtUtc >= todayUtc && l.IsSuccess, cancellationToken);

                if (todaySent >= config.DailyLimit)
                {
                    log.MarkAsFailed($"سقف ارسال روزانه پیامک ({config.DailyLimit} پیامک) به پایان رسیده است.");
                    await _context.SaveChangesAsync(cancellationToken);
                    return false;
                }
            }
        }

        // Find Template
        var template = await _context.NotificationTemplates
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Type == log.NotificationType && t.Channel == log.Channel && t.IsActive, cancellationToken);

        if (template == null)
        {
            log.MarkAsFailed($"قالب فعال برای رویداد '{log.NotificationType}' یافت نشد.");
            await _context.SaveChangesAsync(cancellationToken);
            return false;
        }

        bool isSuccess = false;
        string? errorMessage = null;
        string? messageId = null;
        decimal? cost = null;
        string providerName = "Unknown";

        try
        {
            if (log.Channel == NotificationChannel.Sms)
            {
                var provider = smsProvider ?? await _smsProviderFactory.GetActiveProviderAsync(cancellationToken);
                providerName = provider.ProviderName;

                if (template.SendType.Equals("Verify", StringComparison.OrdinalIgnoreCase) && template.ExternalTemplateId.HasValue)
                {
                    // Verify Template SMS
                    IReadOnlyList<SmsParameter> parameters = Array.Empty<SmsParameter>();
                    if (!string.IsNullOrWhiteSpace(log.PayloadJson))
                    {
                        try
                        {
                            var dict = JsonSerializer.Deserialize<Dictionary<string, string>>(log.PayloadJson);
                            if (dict != null)
                            {
                                parameters = dict.Select(kv => new SmsParameter(kv.Key, kv.Value)).ToList();
                            }
                        }
                        catch { }
                    }

                    if (parameters.Count == 0)
                    {
                        parameters = ParseParametersFromContent(log.Content, template);
                    }

                    var verifyReq = new SmsVerifyRequest(log.Recipient, template.ExternalTemplateId.Value, parameters, config?.LineNumber);
                    var sendResult = await provider.SendVerifyAsync(verifyReq, cancellationToken);

                    isSuccess = sendResult.IsSuccess;
                    errorMessage = sendResult.ErrorMessage;
                    messageId = sendResult.MessageId;
                    cost = sendResult.Cost;

                    if (!isSuccess && sendResult.IsTransientError && log.RetryCount < 3)
                    {
                        log.IncrementRetry();
                        log.MarkAsFailed($"خطای موقت: {errorMessage} (تلاش {log.RetryCount})", canRetry: true);
                        await _context.SaveChangesAsync(cancellationToken);
                        return false;
                    }
                }
                else
                {
                    // Normal Bulk/Pattern SMS
                    var sendReq = new SmsSendRequest(log.Recipient, log.Content, config?.LineNumber);
                    var sendResult = await provider.SendAsync(sendReq, cancellationToken);

                    isSuccess = sendResult.IsSuccess;
                    errorMessage = sendResult.ErrorMessage;
                    messageId = sendResult.MessageId;
                    cost = sendResult.Cost;

                    if (!isSuccess && sendResult.IsTransientError && log.RetryCount < 3)
                    {
                        log.IncrementRetry();
                        log.MarkAsFailed($"خطای موقت: {errorMessage} (تلاش {log.RetryCount})", canRetry: true);
                        await _context.SaveChangesAsync(cancellationToken);
                        return false;
                    }
                }
            }
            else
            {
                // Email
                providerName = "MockEmailService";
                isSuccess = await _emailService.SendEmailAsync(log.Recipient, log.Subject ?? "اعلان فروشگاه", log.Content, cancellationToken);
                messageId = $"EMAIL-{Guid.NewGuid():N}";
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception while processing notification log {LogId}", logId);
            isSuccess = false;
            errorMessage = ex.Message;
            if (log.RetryCount < 3)
            {
                log.IncrementRetry();
            }
        }

        if (isSuccess)
        {
            log.MarkAsSubmitted(messageId, cost, providerName);
        }
        else
        {
            log.MarkAsFailed(errorMessage ?? "ارسال ناموفق پیامک");
        }

        await _context.SaveChangesAsync(cancellationToken);
        return isSuccess;
    }

    private static IReadOnlyList<SmsParameter> ParseParametersFromContent(string content, NotificationTemplate template)
    {
        var parameters = new List<SmsParameter>();

        if (!string.IsNullOrWhiteSpace(template.ExpectedParameters))
        {
            var expectedKeys = template.ExpectedParameters.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            foreach (var key in expectedKeys)
            {
                // Look for token pattern or default placeholder
                parameters.Add(new SmsParameter(key, "مقدار"));
            }
        }

        if (parameters.Count == 0)
        {
            parameters.Add(new SmsParameter("Code", "12345"));
        }

        return parameters;
    }
}

using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Shop.Application.Common;
using Shop.Application.Modules.Notifications;
using Shop.Domain.Modules.Notifications;
using Shop.Infrastructure.Persistence;

namespace Shop.Infrastructure.Services.Notifications;

public class SmsConfigurationService : ISmsConfigurationService
{
    private readonly ShopDbContext _context;
    private readonly ISmsProviderFactory _providerFactory;
    private readonly ILogger<SmsConfigurationService> _logger;

    public SmsConfigurationService(
        ShopDbContext context,
        ISmsProviderFactory providerFactory,
        ILogger<SmsConfigurationService> logger)
    {
        _context = context;
        _providerFactory = providerFactory;
        _logger = logger;
    }

    private async Task<SmsConfiguration> GetOrCreateDefaultConfigAsync(CancellationToken cancellationToken)
    {
        var config = await _context.SmsConfigurations.FirstOrDefaultAsync(cancellationToken);
        if (config == null)
        {
            config = SmsConfiguration.CreateDefault();
            _context.SmsConfigurations.Add(config);
            await _context.SaveChangesAsync(cancellationToken);
        }
        return config;
    }

    public async Task<SmsSettingsDto> GetSettingsAsync(CancellationToken cancellationToken = default)
    {
        var config = await GetOrCreateDefaultConfigAsync(cancellationToken);

        return new SmsSettingsDto(
            ProviderName: config.ProviderName,
            IsEnabled: config.IsEnabled,
            IsConfigured: !string.IsNullOrWhiteSpace(config.ApiKey),
            ApiKeyMasked: config.GetMaskedApiKey(),
            LineNumber: config.LineNumber,
            BaseUrl: config.BaseUrl,
            TimeoutSeconds: config.TimeoutSeconds,
            IsSandbox: config.IsSandbox,
            DailyLimit: config.DailyLimit,
            OtpCooldownSeconds: config.OtpCooldownSeconds,
            LastTestedAtUtc: config.LastTestedAtUtc,
            LastTestSuccess: config.LastTestSuccess,
            LastTestMessage: config.LastTestMessage,
            LastSentAtUtc: config.LastSentAtUtc,
            LastSentStatus: config.LastSentStatus);
    }

    public async Task<SmsSettingsDto> UpdateSettingsAsync(UpdateSmsSettingsDto dto, string? modifiedBy = null, CancellationToken cancellationToken = default)
    {
        var config = await GetOrCreateDefaultConfigAsync(cancellationToken);

        // Security: If ApiKey is not provided or contains mask characters, preserve existing
        string? newApiKey = null;
        if (!string.IsNullOrWhiteSpace(dto.ApiKey) && !dto.ApiKey.Contains('•') && !dto.ApiKey.Contains('*'))
        {
            newApiKey = dto.ApiKey.Trim();
        }

        config.UpdateSettings(
            providerName: dto.ProviderName,
            isEnabled: dto.IsEnabled,
            apiKey: newApiKey,
            lineNumber: dto.LineNumber,
            baseUrl: dto.BaseUrl,
            timeoutSeconds: dto.TimeoutSeconds,
            isSandbox: dto.IsSandbox,
            dailyLimit: dto.DailyLimit,
            otpCooldownSeconds: dto.OtpCooldownSeconds,
            modifiedBy: modifiedBy);

        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("SMS settings updated. Provider: {Provider}, Enabled: {Enabled}, Sandbox: {Sandbox}",
            config.ProviderName, config.IsEnabled, config.IsSandbox);

        return await GetSettingsAsync(cancellationToken);
    }

    public async Task<SmsProviderHealthResult> TestConnectionAsync(CancellationToken cancellationToken = default)
    {
        var config = await GetOrCreateDefaultConfigAsync(cancellationToken);
        var provider = _providerFactory.GetProvider(config.ProviderName) 
            ?? await _providerFactory.GetActiveProviderAsync(cancellationToken);

        var result = await provider.CheckHealthAsync(cancellationToken);

        config.RecordTestResult(result.IsHealthy, result.Message ?? (result.IsHealthy ? "ارتباط برقرار است." : "خطا در برقراری ارتباط."));
        await _context.SaveChangesAsync(cancellationToken);

        return result;
    }

    public async Task<SmsSendResult> SendTestSmsAsync(string recipient, string? message = null, CancellationToken cancellationToken = default)
    {
        var config = await GetOrCreateDefaultConfigAsync(cancellationToken);
        if (!config.IsEnabled && !config.IsSandbox)
        {
            return SmsSendResult.Failed("سرویس پیامک در تنظیمات غیرفعال است. ابتدا آن را فعال نمایید.");
        }

        var provider = _providerFactory.GetProvider(config.ProviderName) 
            ?? await _providerFactory.GetActiveProviderAsync(cancellationToken);

        var body = !string.IsNullOrWhiteSpace(message) 
            ? message.Trim() 
            : $"پیامک آزمایشی فروشگاه در تاریخ {DateTime.UtcNow:yyyy/MM/dd HH:mm} با موفقیت ارسال گردید.";

        var req = new SmsSendRequest(recipient, body, config.LineNumber);
        var result = await provider.SendAsync(req, cancellationToken);

        // Record to audit log
        var log = NotificationLog.Create(
            recipient: recipient,
            channel: NotificationChannel.Sms,
            notificationType: "TestSms",
            subject: "پیامک آزمایشی",
            content: body,
            isSuccess: result.IsSuccess,
            errorMessage: result.ErrorMessage,
            provider: provider.ProviderName,
            messageId: result.MessageId,
            status: result.IsSuccess ? NotificationStatus.Submitted : NotificationStatus.Failed,
            cost: result.Cost);

        await _context.NotificationLogs.AddAsync(log, cancellationToken);

        config.RecordSendResult(result.IsSuccess, result.IsSuccess ? "Success" : "Failed");
        await _context.SaveChangesAsync(cancellationToken);

        return result;
    }

    public async Task<SmsOverviewDto> GetOverviewAsync(CancellationToken cancellationToken = default)
    {
        var config = await GetOrCreateDefaultConfigAsync(cancellationToken);

        var todayUtc = DateTime.UtcNow.Date;
        var query = _context.NotificationLogs.AsNoTracking().Where(l => l.Channel == NotificationChannel.Sms);

        var todayTotal = await query.CountAsync(l => l.SentAtUtc >= todayUtc, cancellationToken);
        var todaySuccess = await query.CountAsync(l => l.SentAtUtc >= todayUtc && l.IsSuccess, cancellationToken);
        var todayFailed = await query.CountAsync(l => l.SentAtUtc >= todayUtc && !l.IsSuccess, cancellationToken);
        var pendingQueue = await query.CountAsync(l => l.Status == NotificationStatus.Pending || l.Status == NotificationStatus.Processing, cancellationToken);

        var recentLogs = await query
            .OrderByDescending(l => l.SentAtUtc)
            .Take(10)
            .Select(l => new NotificationLogSummaryDto(
                l.Id,
                l.Recipient,
                l.Channel.ToString(),
                l.NotificationType,
                l.Provider,
                l.MessageId,
                l.Status.ToString(),
                l.IsSuccess,
                l.ErrorMessage,
                l.SentAtUtc,
                l.OrderId,
                l.Cost,
                l.RetryCount))
            .ToListAsync(cancellationToken);

        var recentErrors = await query
            .Where(l => !l.IsSuccess)
            .OrderByDescending(l => l.SentAtUtc)
            .Take(10)
            .Select(l => new NotificationLogSummaryDto(
                l.Id,
                l.Recipient,
                l.Channel.ToString(),
                l.NotificationType,
                l.Provider,
                l.MessageId,
                l.Status.ToString(),
                l.IsSuccess,
                l.ErrorMessage,
                l.SentAtUtc,
                l.OrderId,
                l.Cost,
                l.RetryCount))
            .ToListAsync(cancellationToken);

        var lastHealth = config.LastTestedAtUtc.HasValue
            ? new SmsProviderHealthResult(
                IsHealthy: config.LastTestSuccess ?? false,
                Balance: null,
                Message: config.LastTestMessage,
                LatencyMs: 0)
            : null;

        return new SmsOverviewDto(
            IsServiceEnabled: config.IsEnabled,
            ActiveProvider: config.ProviderName,
            TodayTotalSent: todayTotal,
            TodaySuccessful: todaySuccess,
            TodayFailed: todayFailed,
            PendingQueueCount: pendingQueue,
            RecentLogs: recentLogs,
            RecentErrors: recentErrors,
            LastHealthCheck: lastHealth);
    }
}

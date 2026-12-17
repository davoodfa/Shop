using System.Threading.Channels;
using Hangfire;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Shop.Application.Modules.Notifications;

namespace Shop.Infrastructure.Services.Notifications;

public interface INotificationBackgroundDispatcher
{
    void Dispatch(Guid logId);
}

public interface INotificationJob
{
    Task ExecuteAsync(Guid logId);
}

public class NotificationJob : INotificationJob
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<NotificationJob> _logger;

    public NotificationJob(IServiceProvider serviceProvider, ILogger<NotificationJob> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    [AutomaticRetry(Attempts = 3, OnAttemptsExceeded = AttemptsExceededAction.Fail)]
    public async Task ExecuteAsync(Guid logId)
    {
        using var scope = _serviceProvider.CreateScope();
        var notificationService = scope.ServiceProvider.GetRequiredService<INotificationService>();
        await notificationService.ProcessPendingNotificationAsync(logId);
    }
}

public class NotificationBackgroundDispatcher : INotificationBackgroundDispatcher
{
    private readonly IServiceProvider _serviceProvider;
    private readonly Channel<Guid> _fallbackChannel = Channel.CreateUnbounded<Guid>();
    private readonly ILogger<NotificationBackgroundDispatcher> _logger;

    public NotificationBackgroundDispatcher(IServiceProvider serviceProvider, ILogger<NotificationBackgroundDispatcher> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    public ChannelReader<Guid> FallbackReader => _fallbackChannel.Reader;

    public void Dispatch(Guid logId)
    {
        try
        {
            // Check if Hangfire IBackgroundJobClient is available
            using var scope = _serviceProvider.CreateScope();
            var hangfireClient = scope.ServiceProvider.GetService<IBackgroundJobClient>();
            if (hangfireClient != null)
            {
                hangfireClient.Enqueue<INotificationJob>(j => j.ExecuteAsync(logId));
                _logger.LogInformation("Enqueued notification log {LogId} in Hangfire queue.", logId);
                return;
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not enqueue to Hangfire. Falling back to background channel for log {LogId}.", logId);
        }

        // Fallback channel dispatch
        _fallbackChannel.Writer.TryWrite(logId);
    }
}

public class NotificationBackgroundWorker : BackgroundService
{
    private readonly NotificationBackgroundDispatcher _dispatcher;
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<NotificationBackgroundWorker> _logger;

    public NotificationBackgroundWorker(
        NotificationBackgroundDispatcher dispatcher,
        IServiceProvider serviceProvider,
        ILogger<NotificationBackgroundWorker> logger)
    {
        _dispatcher = dispatcher;
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Notification Fallback Background Worker started.");

        while (!stoppingToken.IsCancellationRequested && await _dispatcher.FallbackReader.WaitToReadAsync(stoppingToken))
        {
            while (_dispatcher.FallbackReader.TryRead(out var logId))
            {
                try
                {
                    using var scope = _serviceProvider.CreateScope();
                    var notificationService = scope.ServiceProvider.GetRequiredService<INotificationService>();
                    await notificationService.ProcessPendingNotificationAsync(logId, stoppingToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to process notification log {LogId} in background worker.", logId);
                }
            }
        }
    }
}

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Shop.Application.Modules.Inventory;

namespace Shop.Infrastructure.Services.Inventory;

/// <summary>
/// Configuration for the expired reservation release background service.
/// </summary>
public class ExpiredReservationReleaseOptions
{
    public const string SectionName = "Inventory:ExpiredReservationRelease";

    /// <summary>
    /// Interval between cleanup runs. Default: 5 minutes.
    /// </summary>
    public TimeSpan Interval { get; set; } = TimeSpan.FromMinutes(5);

    /// <summary>
    /// Whether the service is enabled. Default: true.
    /// </summary>
    public bool Enabled { get; set; } = true;
}

/// <summary>
/// Background service that periodically releases expired stock reservations.
/// </summary>
public class ExpiredReservationReleaseService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<ExpiredReservationReleaseService> _logger;
    private readonly ExpiredReservationReleaseOptions _options;

    public ExpiredReservationReleaseService(
        IServiceProvider serviceProvider,
        ILogger<ExpiredReservationReleaseService> logger,
        IOptions<ExpiredReservationReleaseOptions> options)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
        _options = options.Value;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.Enabled)
        {
            _logger.LogInformation("Expired reservation release service is disabled.");
            return;
        }

        _logger.LogInformation("Expired reservation release service started with interval {Interval}.", _options.Interval);

        // Initial delay to let the application fully start
        await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ReleaseExpiredReservationsAsync(stoppingToken);
            }
            catch (OperationCanceledException)
            {
                // Expected when stopping
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while releasing expired reservations.");
            }

            try
            {
                await Task.Delay(_options.Interval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }

        _logger.LogInformation("Expired reservation release service stopped.");
    }

    private async Task ReleaseExpiredReservationsAsync(CancellationToken cancellationToken)
    {
        using var scope = _serviceProvider.CreateScope();
        var inventoryService = scope.ServiceProvider.GetRequiredService<IInventoryService>();

        _logger.LogDebug("Checking for expired stock reservations...");

        var result = await inventoryService.ReleaseExpiredReservationsAsync(cancellationToken);

        if (result.IsSuccess && result.Value > 0)
        {
            _logger.LogInformation("Released {Count} expired stock reservations.", result.Value);
        }
        else if (result.IsFailure)
        {
            _logger.LogWarning("Failed to release expired reservations: {Error}", result.Error.Description);
        }
        else
        {
            _logger.LogDebug("No expired reservations found.");
        }
    }
}
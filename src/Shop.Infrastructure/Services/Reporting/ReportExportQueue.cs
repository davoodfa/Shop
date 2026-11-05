using System.Collections.Concurrent;
using System.Threading.Channels;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Shop.Application.Modules.Reports;

namespace Shop.Infrastructure.Services.Reporting;

public record ReportExportTask(
    Guid ExportId,
    string ReportType,
    string Format,
    string RequestedBy,
    DateTime CreatedAtUtc);

public class InMemoryReportExportQueue : IReportExportQueue
{
    private readonly Channel<ReportExportTask> _channel = Channel.CreateUnbounded<ReportExportTask>();
    private readonly ConcurrentDictionary<Guid, ReportExportStatusDto> _exports = new();

    public Guid EnqueueExport(string reportType, string format, string requestedBy)
    {
        var id = Guid.NewGuid();
        var status = new ReportExportStatusDto(
            id,
            reportType,
            format,
            "Pending",
            null,
            null,
            DateTime.UtcNow,
            null);

        _exports[id] = status;
        _channel.Writer.TryWrite(new ReportExportTask(id, reportType, format, requestedBy, DateTime.UtcNow));
        return id;
    }

    public ReportExportStatusDto? GetExportStatus(Guid exportId)
    {
        _exports.TryGetValue(exportId, out var status);
        return status;
    }

    public void UpdateStatus(Guid exportId, string status, string? downloadUrl = null, string? error = null)
    {
        if (_exports.TryGetValue(exportId, out var current))
        {
            _exports[exportId] = current with
            {
                Status = status,
                DownloadUrl = downloadUrl,
                ErrorMessage = error,
                CompletedAtUtc = (status == "Completed" || status == "Failed") ? DateTime.UtcNow : null
            };
        }
    }

    public ChannelReader<ReportExportTask> Reader => _channel.Reader;
}

public class ReportExportBackgroundService : BackgroundService
{
    private readonly InMemoryReportExportQueue _queue;
    private readonly ILogger<ReportExportBackgroundService> _logger;

    public ReportExportBackgroundService(
        InMemoryReportExportQueue queue,
        ILogger<ReportExportBackgroundService> logger)
    {
        _queue = queue;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Report Export Background Service started.");

        while (!stoppingToken.IsCancellationRequested && await _queue.Reader.WaitToReadAsync(stoppingToken))
        {
            while (_queue.Reader.TryRead(out var task))
            {
                try
                {
                    _queue.UpdateStatus(task.ExportId, "Processing");
                    _logger.LogInformation("Processing report export {ExportId} for {ReportType} ({Format})", task.ExportId, task.ReportType, task.Format);

                    // Simulate heavy report generation / file creation
                    await Task.Delay(50, stoppingToken);

                    var downloadUrl = $"/api/v1/admin/reports/exports/{task.ExportId}/download";
                    _queue.UpdateStatus(task.ExportId, "Completed", downloadUrl);
                    _logger.LogInformation("Successfully completed report export {ExportId}", task.ExportId);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to process report export {ExportId}", task.ExportId);
                    _queue.UpdateStatus(task.ExportId, "Failed", null, ex.Message);
                }
            }
        }
    }
}

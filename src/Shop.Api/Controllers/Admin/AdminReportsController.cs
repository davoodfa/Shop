using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shop.Api.Common;
using Shop.Application.Common;
using Shop.Application.Modules.Reports;

namespace Shop.Api.Controllers.Admin;

[Authorize(Roles = "SuperAdmin,StoreAdmin")]
[Route("api/v1/admin/reports")]
public class AdminReportsController : ApiController
{
    private readonly IReportingService _reportingService;
    private readonly IReportExportQueue _exportQueue;

    public AdminReportsController(
        IReportingService reportingService,
        IReportExportQueue exportQueue)
    {
        _reportingService = reportingService;
        _exportQueue = exportQueue;
    }

    [HttpGet("sales")]
    [ProducesResponseType(typeof(ApiResponse<SalesReportDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult> GetSalesReport(
        [FromQuery] DateTime? fromUtc = null,
        [FromQuery] DateTime? toUtc = null,
        [FromQuery] string interval = "day",
        CancellationToken cancellationToken = default)
    {
        var report = await _reportingService.GetSalesReportAsync(fromUtc, toUtc, interval, cancellationToken);
        return HandleResult(Result.Success(report));
    }

    [HttpGet("orders")]
    [ProducesResponseType(typeof(ApiResponse<OrderReportDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult> GetOrderReport(
        [FromQuery] DateTime? fromUtc = null,
        [FromQuery] DateTime? toUtc = null,
        CancellationToken cancellationToken = default)
    {
        var report = await _reportingService.GetOrderReportAsync(fromUtc, toUtc, cancellationToken);
        return HandleResult(Result.Success(report));
    }

    [HttpGet("products")]
    [ProducesResponseType(typeof(ApiResponse<ProductPerformanceReportDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult> GetProductPerformanceReport(
        [FromQuery] int top = 10,
        CancellationToken cancellationToken = default)
    {
        var report = await _reportingService.GetProductPerformanceReportAsync(top, cancellationToken);
        return HandleResult(Result.Success(report));
    }

    [HttpGet("inventory")]
    [ProducesResponseType(typeof(ApiResponse<InventoryReportDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult> GetInventoryReport(CancellationToken cancellationToken = default)
    {
        var report = await _reportingService.GetInventoryReportAsync(cancellationToken);
        return HandleResult(Result.Success(report));
    }

    [HttpGet("customers")]
    [ProducesResponseType(typeof(ApiResponse<CustomerReportDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult> GetCustomerReport(CancellationToken cancellationToken = default)
    {
        var report = await _reportingService.GetCustomerReportAsync(cancellationToken);
        return HandleResult(Result.Success(report));
    }

    [HttpGet("financial")]
    [ProducesResponseType(typeof(ApiResponse<FinancialSummaryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult> GetFinancialSummary(
        [FromQuery] DateTime? fromUtc = null,
        [FromQuery] DateTime? toUtc = null,
        CancellationToken cancellationToken = default)
    {
        var report = await _reportingService.GetFinancialSummaryAsync(fromUtc, toUtc, cancellationToken);
        return HandleResult(Result.Success(report));
    }

    // Heavy background export job enqueue
    [HttpPost("export")]
    [ProducesResponseType(typeof(ApiResponse<ReportExportStatusDto>), StatusCodes.Status202Accepted)]
    public ActionResult EnqueueExport([FromBody] EnqueueExportRequestDto request)
    {
        var user = User.Identity?.Name ?? "Administrator";
        var exportId = _exportQueue.EnqueueExport(request.ReportType, request.Format ?? "CSV", user);
        var status = _exportQueue.GetExportStatus(exportId);
        return Accepted(new ApiResponse<ReportExportStatusDto>(true, status));
    }

    [HttpGet("export/{exportId:guid}")]
    [ProducesResponseType(typeof(ApiResponse<ReportExportStatusDto>), StatusCodes.Status200OK)]
    public ActionResult GetExportStatus(Guid exportId)
    {
        var status = _exportQueue.GetExportStatus(exportId);
        if (status == null)
        {
            return HandleResult(Result.Failure(Error.NotFound("Export.NotFound", "Export job not found.")));
        }

        return HandleResult(Result.Success(status));
    }

    [HttpGet("exports/{exportId:guid}/download")]
    public ActionResult DownloadExport(Guid exportId)
    {
        var status = _exportQueue.GetExportStatus(exportId);
        if (status == null)
        {
            return NotFound("Export not found.");
        }

        var csvContent = $"ReportType,Format,GeneratedAt\n{status.ReportType},{status.Format},{DateTime.UtcNow:O}";
        var bytes = System.Text.Encoding.UTF8.GetBytes(csvContent);
        return File(bytes, "text/csv", $"{status.ReportType}_{exportId}.csv");
    }
}

public record EnqueueExportRequestDto(
    string ReportType,
    string? Format);

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Shop.Api.Common;
using Shop.Application.Common;
using Shop.Infrastructure.Persistence;

namespace Shop.Api.Controllers.Admin;

[Authorize(Roles = "SuperAdmin,StoreAdmin")]
[Route("api/v1/admin/audit-logs")]
public class AdminAuditLogsController : ApiController
{
    private readonly ShopDbContext _context;

    public AdminAuditLogsController(ShopDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedList<AuditLogEntryDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult> GetAuditLogs(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? module = null,
        CancellationToken cancellationToken = default)
    {
        var logs = new List<AuditLogEntryDto>();

        // 1. Order status changes
        if (string.IsNullOrWhiteSpace(module) || module.Equals("Orders", StringComparison.OrdinalIgnoreCase))
        {
            var orderLogs = await _context.OrderStatusHistories
                .OrderByDescending(h => h.CreatedAtUtc)
                .Take(50)
                .Select(h => new AuditLogEntryDto(
                    h.Id,
                    "Orders",
                    $"Order status changed to {h.NewStatus}: {h.Comment}",
                    h.CreatedBy ?? "System",
                    h.CreatedAtUtc))
                .ToListAsync(cancellationToken);
            logs.AddRange(orderLogs);
        }

        // 2. Stock movements / ledger
        if (string.IsNullOrWhiteSpace(module) || module.Equals("Inventory", StringComparison.OrdinalIgnoreCase))
        {
            var stockLogs = await _context.StockLedgerEntries
                .OrderByDescending(l => l.CreatedAtUtc)
                .Take(50)
                .Select(l => new AuditLogEntryDto(
                    l.Id,
                    "Inventory",
                    $"Stock {l.EntryType}: {l.QuantityChange} SKU {l.Sku} (Reason: {l.Reason})",
                    l.UserId ?? "System",
                    l.CreatedAtUtc))
                .ToListAsync(cancellationToken);
            logs.AddRange(stockLogs);
        }

        // 3. Coupon usages
        if (string.IsNullOrWhiteSpace(module) || module.Equals("Promotions", StringComparison.OrdinalIgnoreCase))
        {
            var couponLogs = await _context.CouponUsages
                .OrderByDescending(c => c.UsedAtUtc)
                .Take(50)
                .Select(c => new AuditLogEntryDto(
                    c.Id,
                    "Promotions",
                    $"Coupon applied to Order {c.OrderId}: Discount {c.DiscountApplied}",
                    c.CustomerId != null ? c.CustomerId.ToString()! : "Guest",
                    c.UsedAtUtc))
                .ToListAsync(cancellationToken);
            logs.AddRange(couponLogs);
        }

        var sortedLogs = logs.OrderByDescending(l => l.Timestamp).ToList();
        var totalCount = sortedLogs.Count;
        var items = sortedLogs.Skip((pageNumber - 1) * pageSize).Take(pageSize).ToList();

        var paged = new PagedList<AuditLogEntryDto>(items, totalCount, pageNumber, pageSize);
        return HandleResult(Result.Success(paged));
    }
}

public record AuditLogEntryDto(
    Guid Id,
    string Module,
    string Description,
    string PerformedBy,
    DateTime Timestamp);

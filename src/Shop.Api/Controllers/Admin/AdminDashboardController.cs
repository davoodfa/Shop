using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Shop.Api.Common;
using Shop.Application.Common;
using Shop.Domain.Modules.Orders;
using Shop.Infrastructure.Persistence;

namespace Shop.Api.Controllers.Admin;

[Authorize(Roles = "SuperAdmin,StoreAdmin,OrderManager")]
[Route("api/v1/admin/dashboard")]
public class AdminDashboardController : ApiController
{
    private readonly ShopDbContext _context;

    public AdminDashboardController(ShopDbContext context)
    {
        _context = context;
    }

    [HttpGet("stats")]
    [ProducesResponseType(typeof(ApiResponse<DashboardStatsDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult> GetStats(CancellationToken cancellationToken)
    {
        var totalSales = await _context.Orders
            .Where(o => o.Status != OrderStatus.Cancelled && o.Status != OrderStatus.PendingPayment)
            .SumAsync(o => (decimal?)o.TotalAmount, cancellationToken) ?? 0m;

        var ordersCount = await _context.Orders.CountAsync(cancellationToken);
        var pendingOrdersCount = await _context.Orders
            .CountAsync(o => o.Status == OrderStatus.PendingPayment || o.Status == OrderStatus.Processing, cancellationToken);

        var customersCount = await _context.Users
            .CountAsync(u => u.UserRoles.Any(r => r.Role.Name == "Customer"), cancellationToken);

        var productsCount = await _context.Products.CountAsync(cancellationToken);

        var lowStockCount = await _context.StockItems
            .CountAsync(s => (s.QuantityOnHand - s.QuantityReserved) <= 5, cancellationToken);

        var recentOrders = await _context.Orders
            .OrderByDescending(o => o.CreatedAtUtc)
            .Take(5)
            .Select(o => new RecentOrderDto(
                o.Id,
                o.OrderNumber,
                o.ShippingAddress != null ? o.ShippingAddress.FullName : (o.CustomerEmail ?? "Guest"),
                o.TotalAmount,
                o.Currency,
                o.Status.ToString(),
                o.Status == OrderStatus.Paid ? "Succeeded" : (o.Status == OrderStatus.PendingPayment ? "Pending" : "Confirmed"),
                o.CreatedAtUtc))
            .ToListAsync(cancellationToken);

        var stats = new DashboardStatsDto(
            totalSales,
            ordersCount,
            pendingOrdersCount,
            customersCount,
            productsCount,
            lowStockCount,
            recentOrders);

        return HandleResult(Result.Success(stats));
    }
}

public record RecentOrderDto(
    Guid Id,
    string OrderNumber,
    string CustomerName,
    decimal TotalAmount,
    string Currency,
    string Status,
    string PaymentStatus,
    DateTime CreatedAtUtc);

public record DashboardStatsDto(
    decimal TotalSales,
    int OrdersCount,
    int PendingOrdersCount,
    int CustomersCount,
    int ProductsCount,
    int LowStockCount,
    IReadOnlyList<RecentOrderDto> RecentOrders);

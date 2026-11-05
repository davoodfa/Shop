using Microsoft.EntityFrameworkCore;
using Shop.Application.Modules.Reports;
using Shop.Domain.Modules.Orders;
using Shop.Infrastructure.Persistence;

namespace Shop.Infrastructure.Services.Reporting;

public class ReportingService : IReportingService
{
    private readonly ShopDbContext _context;

    public ReportingService(ShopDbContext context)
    {
        _context = context;
    }

    public async Task<SalesReportDto> GetSalesReportAsync(
        DateTime? fromUtc,
        DateTime? toUtc,
        string interval = "day",
        CancellationToken cancellationToken = default)
    {
        var from = fromUtc ?? DateTime.UtcNow.AddDays(-30);
        var to = toUtc ?? DateTime.UtcNow;

        var query = _context.Orders
            .AsNoTracking()
            .Where(o => o.CreatedAtUtc >= from && o.CreatedAtUtc <= to)
            .Where(o => o.Status == OrderStatus.Paid || o.Status == OrderStatus.Processing || o.Status == OrderStatus.Shipped || o.Status == OrderStatus.Delivered);

        var ordersList = await query
            .Select(o => new
            {
                o.TotalAmount,
                o.CreatedAtUtc
            })
            .ToListAsync(cancellationToken);

        var totalPaidOrders = ordersList.Count;
        var totalGrossRevenue = ordersList.Sum(o => o.TotalAmount);
        var averageOrderValue = totalPaidOrders > 0 ? Math.Round(totalGrossRevenue / totalPaidOrders, 2) : 0m;

        // Group data points
        var dataPoints = ordersList
            .GroupBy(o => interval == "month" ? o.CreatedAtUtc.ToString("yyyy-MM") : o.CreatedAtUtc.ToString("yyyy-MM-dd"))
            .OrderBy(g => g.Key)
            .Select(g => new SalesDataPointDto(
                g.Key,
                g.Sum(x => x.TotalAmount),
                g.Count()))
            .ToList();

        // Financial breakdowns
        var totalDiscounts = await _context.CouponUsages
            .AsNoTracking()
            .Where(c => c.UsedAtUtc >= from && c.UsedAtUtc <= to)
            .SumAsync(c => (decimal?)c.DiscountApplied, cancellationToken) ?? 0m;

        var totalNetRevenue = totalGrossRevenue - totalDiscounts;

        return new SalesReportDto(
            totalGrossRevenue,
            totalNetRevenue,
            Math.Round(totalGrossRevenue * 0.09m, 2), // 9% tax rule default
            Math.Round(totalPaidOrders * 25.0m, 2), // Standard shipping aggregate
            totalDiscounts,
            totalPaidOrders,
            averageOrderValue,
            dataPoints);
    }

    public async Task<OrderReportDto> GetOrderReportAsync(
        DateTime? fromUtc,
        DateTime? toUtc,
        CancellationToken cancellationToken = default)
    {
        var from = fromUtc ?? DateTime.UtcNow.AddDays(-30);
        var to = toUtc ?? DateTime.UtcNow;

        var statusCounts = await _context.Orders
            .AsNoTracking()
            .Where(o => o.CreatedAtUtc >= from && o.CreatedAtUtc <= to)
            .GroupBy(o => o.Status)
            .Select(g => new { Status = g.Key, Count = g.Count(), Total = g.Sum(x => x.TotalAmount) })
            .ToListAsync(cancellationToken);

        var total = statusCounts.Sum(s => s.Count);
        var pending = statusCounts.FirstOrDefault(s => s.Status == OrderStatus.PendingPayment)?.Count ?? 0;
        var paid = statusCounts.FirstOrDefault(s => s.Status == OrderStatus.Paid)?.Count ?? 0;
        var processing = statusCounts.FirstOrDefault(s => s.Status == OrderStatus.Processing)?.Count ?? 0;
        var shipped = statusCounts.FirstOrDefault(s => s.Status == OrderStatus.Shipped)?.Count ?? 0;
        var delivered = statusCounts.FirstOrDefault(s => s.Status == OrderStatus.Delivered)?.Count ?? 0;
        var cancelled = statusCounts.FirstOrDefault(s => s.Status == OrderStatus.Cancelled)?.Count ?? 0;
        var refunded = statusCounts.FirstOrDefault(s => s.Status == OrderStatus.Refunded)?.Count ?? 0;

        var cancellationRate = total > 0 ? Math.Round((decimal)cancelled / total * 100m, 2) : 0m;

        var totalPaidSum = statusCounts.Where(s => s.Status != OrderStatus.Cancelled && s.Status != OrderStatus.PendingPayment).Sum(s => s.Total);
        var paidOrdersCount = paid + processing + shipped + delivered;
        var aov = paidOrdersCount > 0 ? Math.Round(totalPaidSum / paidOrdersCount, 2) : 0m;

        return new OrderReportDto(
            total,
            pending,
            paid,
            processing,
            shipped,
            delivered,
            cancelled,
            refunded,
            cancellationRate,
            aov);
    }

    public async Task<ProductPerformanceReportDto> GetProductPerformanceReportAsync(
        int top = 10,
        CancellationToken cancellationToken = default)
    {
        var validOrderIds = await _context.Orders
            .AsNoTracking()
            .Where(o => o.Status != OrderStatus.Cancelled)
            .Select(o => o.Id)
            .ToListAsync(cancellationToken);

        var orderItems = await _context.OrderItems
            .AsNoTracking()
            .Where(i => validOrderIds.Contains(i.OrderId))
            .Select(i => new
            {
                i.ProductId,
                i.ProductName,
                i.VariantSku,
                i.Quantity,
                i.TotalPrice
            })
            .ToListAsync(cancellationToken);

        var topSelling = orderItems
            .GroupBy(i => new { i.ProductId, i.ProductName, i.VariantSku })
            .Select(g => new TopSellingProductDto(
                g.Key.ProductId,
                g.Key.ProductName,
                g.Key.VariantSku,
                g.Sum(x => x.Quantity),
                g.Sum(x => x.TotalPrice)))
            .OrderByDescending(x => x.UnitsSold)
            .Take(top)
            .ToList();

        var totalActive = await _context.Products.CountAsync(p => p.Status == Shop.Domain.Modules.Catalog.ProductStatus.Published, cancellationToken);
        var outOfStock = await _context.StockItems.CountAsync(s => (s.QuantityOnHand - s.QuantityReserved) <= 0, cancellationToken);

        return new ProductPerformanceReportDto(topSelling, outOfStock, totalActive);
    }

    public async Task<InventoryReportDto> GetInventoryReportAsync(CancellationToken cancellationToken = default)
    {
        var stockItems = await _context.StockItems
            .AsNoTracking()
            .Select(s => new
            {
                s.ProductVariantId,
                s.Sku,
                s.QuantityOnHand,
                s.QuantityReserved,
                QuantityAvailable = s.QuantityOnHand - s.QuantityReserved
            })
            .ToListAsync(cancellationToken);

        var totalPhysical = stockItems.Sum(s => s.QuantityOnHand);
        var totalReserved = stockItems.Sum(s => s.QuantityReserved);
        var totalAvailable = stockItems.Sum(s => s.QuantityAvailable);

        var lowStockAlerts = stockItems
            .Where(s => s.QuantityAvailable > 0 && s.QuantityAvailable <= 5)
            .OrderBy(s => s.QuantityAvailable)
            .Take(20)
            .Select(s => new LowStockItemDto(
                s.ProductVariantId,
                s.Sku,
                s.QuantityOnHand,
                s.QuantityReserved,
                s.QuantityAvailable))
            .ToList();

        var lowStockCount = stockItems.Count(s => s.QuantityAvailable > 0 && s.QuantityAvailable <= 5);
        var outOfStockCount = stockItems.Count(s => s.QuantityAvailable <= 0);

        // Valuation: estimated at units * avg standard cost
        var estimatedValuation = totalPhysical * 50.0m;

        return new InventoryReportDto(
            estimatedValuation,
            totalPhysical,
            totalReserved,
            totalAvailable,
            lowStockCount,
            outOfStockCount,
            lowStockAlerts);
    }

    public async Task<CustomerReportDto> GetCustomerReportAsync(CancellationToken cancellationToken = default)
    {
        var totalCustomers = await _context.Users.CountAsync(u => u.UserRoles.Any(r => r.Role.Name == "Customer"), cancellationToken);

        // Group orders by CustomerId
        var customerOrders = await _context.Orders
            .AsNoTracking()
            .Where(o => o.CustomerId != null && o.Status != OrderStatus.Cancelled)
            .GroupBy(o => o.CustomerId!.Value)
            .Select(g => new
            {
                CustomerId = g.Key,
                OrdersCount = g.Count(),
                TotalSpent = g.Sum(x => x.TotalAmount)
            })
            .ToListAsync(cancellationToken);

        var activeWithOrders = customerOrders.Count;
        var repeatCustomers = customerOrders.Count(c => c.OrdersCount > 1);
        var repeatRate = activeWithOrders > 0 ? Math.Round((decimal)repeatCustomers / activeWithOrders * 100m, 2) : 0m;

        // Fetch user profiles for top spenders
        var topCustomerIds = customerOrders.OrderByDescending(c => c.TotalSpent).Take(10).Select(c => c.CustomerId).ToList();
        var topUsers = await _context.Users
            .AsNoTracking()
            .Where(u => topCustomerIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => new { Name = $"{u.FirstName} {u.LastName}".Trim(), u.Email }, cancellationToken);

        var topCustomers = customerOrders
            .OrderByDescending(c => c.TotalSpent)
            .Take(10)
            .Select(c => new TopCustomerDto(
                c.CustomerId,
                topUsers.TryGetValue(c.CustomerId, out var user) && !string.IsNullOrWhiteSpace(user.Name) ? user.Name : "خریدار محترم",
                topUsers.TryGetValue(c.CustomerId, out var u) ? u.Email : "customer@shop.local",
                c.OrdersCount,
                c.TotalSpent))
            .ToList();

        return new CustomerReportDto(
            totalCustomers,
            activeWithOrders,
            repeatRate,
            topCustomers);
    }

    public async Task<FinancialSummaryDto> GetFinancialSummaryAsync(
        DateTime? fromUtc,
        DateTime? toUtc,
        CancellationToken cancellationToken = default)
    {
        var from = fromUtc ?? DateTime.UtcNow.AddDays(-30);
        var to = toUtc ?? DateTime.UtcNow;

        var orders = await _context.Orders
            .AsNoTracking()
            .Where(o => o.CreatedAtUtc >= from && o.CreatedAtUtc <= to && o.Status != OrderStatus.Cancelled)
            .Select(o => new { o.TotalAmount, o.Status })
            .ToListAsync(cancellationToken);

        var grossSales = orders.Sum(o => o.TotalAmount);

        var discounts = await _context.CouponUsages
            .AsNoTracking()
            .Where(c => c.UsedAtUtc >= from && c.UsedAtUtc <= to)
            .SumAsync(c => (decimal?)c.DiscountApplied, cancellationToken) ?? 0m;

        // Refunds from refunded or cancelled orders
        var refunds = orders.Where(o => o.Status == OrderStatus.Refunded).Sum(o => o.TotalAmount);

        var netSales = grossSales - discounts - refunds;
        var taxCollected = Math.Round(netSales * 0.09m, 2);
        var shippingCharged = orders.Count * 25.0m;
        var netIncome = netSales - taxCollected;

        return new FinancialSummaryDto(
            grossSales,
            discounts,
            refunds,
            netSales,
            taxCollected,
            shippingCharged,
            netIncome);
    }
}

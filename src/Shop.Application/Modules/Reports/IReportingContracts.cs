namespace Shop.Application.Modules.Reports;

public interface IReportingService
{
    Task<SalesReportDto> GetSalesReportAsync(DateTime? fromUtc, DateTime? toUtc, string interval = "day", CancellationToken cancellationToken = default);
    Task<OrderReportDto> GetOrderReportAsync(DateTime? fromUtc, DateTime? toUtc, CancellationToken cancellationToken = default);
    Task<ProductPerformanceReportDto> GetProductPerformanceReportAsync(int top = 10, CancellationToken cancellationToken = default);
    Task<InventoryReportDto> GetInventoryReportAsync(CancellationToken cancellationToken = default);
    Task<CustomerReportDto> GetCustomerReportAsync(CancellationToken cancellationToken = default);
    Task<FinancialSummaryDto> GetFinancialSummaryAsync(DateTime? fromUtc, DateTime? toUtc, CancellationToken cancellationToken = default);
}

public interface IReportExportQueue
{
    Guid EnqueueExport(string reportType, string format, string requestedBy);
    ReportExportStatusDto? GetExportStatus(Guid exportId);
}

// Reporting DTOs
public record SalesReportDto(
    decimal TotalGrossRevenue,
    decimal TotalNetRevenue,
    decimal TotalTax,
    decimal TotalShippingFees,
    decimal TotalDiscounts,
    int TotalPaidOrders,
    decimal AverageOrderValue,
    IReadOnlyList<SalesDataPointDto> DataPoints);

public record SalesDataPointDto(
    string Period,
    decimal Revenue,
    int OrdersCount);

public record OrderReportDto(
    int TotalOrders,
    int PendingOrders,
    int PaidOrders,
    int ProcessingOrders,
    int ShippedOrders,
    int DeliveredOrders,
    int CancelledOrders,
    int RefundedOrders,
    decimal CancellationRate,
    decimal AverageOrderValue);

public record ProductPerformanceReportDto(
    IReadOnlyList<TopSellingProductDto> TopSellingProducts,
    int OutOfStockProductsCount,
    int TotalActiveProductsCount);

public record TopSellingProductDto(
    Guid ProductId,
    string ProductName,
    string Sku,
    int UnitsSold,
    decimal TotalRevenue);

public record InventoryReportDto(
    decimal TotalInventoryValuation,
    int TotalPhysicalStock,
    int TotalReservedStock,
    int TotalAvailableStock,
    int LowStockVariantsCount,
    int OutOfStockVariantsCount,
    IReadOnlyList<LowStockItemDto> LowStockAlerts);

public record LowStockItemDto(
    Guid ProductVariantId,
    string Sku,
    int QuantityOnHand,
    int QuantityReserved,
    int QuantityAvailable);

public record CustomerReportDto(
    int TotalCustomers,
    int ActiveCustomersWithOrders,
    decimal RepeatCustomerRate,
    IReadOnlyList<TopCustomerDto> TopCustomers);

public record TopCustomerDto(
    Guid CustomerId,
    string CustomerName,
    string Email,
    int OrdersCount,
    decimal TotalSpent);

public record FinancialSummaryDto(
    decimal GrossSales,
    decimal DiscountsApplied,
    decimal RefundsIssued,
    decimal NetSales,
    decimal TotalTaxesCollected,
    decimal TotalShippingCharged,
    decimal NetOperatingIncome);

public record ReportExportStatusDto(
    Guid ExportId,
    string ReportType,
    string Format,
    string Status, // Pending, Processing, Completed, Failed
    string? DownloadUrl,
    string? ErrorMessage,
    DateTime CreatedAtUtc,
    DateTime? CompletedAtUtc);

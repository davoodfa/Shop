using Microsoft.Extensions.Diagnostics.HealthChecks;
using Shop.Infrastructure.Persistence;

namespace Shop.Api.HealthChecks;

public class DatabaseHealthCheck : IHealthCheck
{
    private readonly ShopDbContext _context;

    public DatabaseHealthCheck(ShopDbContext context)
    {
        _context = context;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            var canConnect = await _context.Database.CanConnectAsync(cancellationToken);
            return canConnect
                ? HealthCheckResult.Healthy("Database connection is healthy and responsive.")
                : HealthCheckResult.Unhealthy("Cannot connect to the SQL Server database.");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("Database health check failed with an exception.", ex);
        }
    }
}

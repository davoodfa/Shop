using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Shop.Application.Modules.Notifications;
using Shop.Infrastructure.Persistence;

namespace Shop.Infrastructure.Services.Notifications;

public class SmsProviderFactory : ISmsProviderFactory
{
    private readonly IEnumerable<ISmsProvider> _providers;
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<SmsProviderFactory> _logger;

    public SmsProviderFactory(
        IEnumerable<ISmsProvider> providers,
        IServiceProvider serviceProvider,
        ILogger<SmsProviderFactory> logger)
    {
        _providers = providers;
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    public async Task<ISmsProvider> GetActiveProviderAsync(CancellationToken cancellationToken = default)
    {
        using var scope = _serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ShopDbContext>();
        var config = await context.SmsConfigurations.AsNoTracking().FirstOrDefaultAsync(cancellationToken);

        // If SMS configuration is not active, not enabled, or has no API key, fallback to MockSmsProvider for development and tests
        if (config == null || (!config.IsEnabled && !config.IsSandbox) || string.IsNullOrWhiteSpace(config.ApiKey))
        {
            var mock = GetProvider("MockSmsProvider");
            if (mock != null) return mock;
        }

        var requestedName = config?.ProviderName ?? SmsIrProvider.Name;
        var provider = GetProvider(requestedName);

        if (provider != null)
        {
            return provider;
        }

        // Fallback to Mock if configured provider is not found
        return _providers.FirstOrDefault(p => p.ProviderName == "MockSmsProvider") 
            ?? _providers.First();
    }

    public ISmsProvider? GetProvider(string providerName)
    {
        if (string.IsNullOrWhiteSpace(providerName)) return null;

        return _providers.FirstOrDefault(p =>
            string.Equals(p.ProviderName, providerName.Trim(), StringComparison.OrdinalIgnoreCase));
    }

    public IReadOnlyList<string> GetAvailableProviderNames()
    {
        return _providers.Select(p => p.ProviderName).Distinct().ToList();
    }
}

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Shop.Application.Common;
using Shop.Application.Modules.Payments;
using Shop.Domain.Modules.Payments;
using Shop.Infrastructure.Persistence;

namespace Shop.Infrastructure.Services.Payments;

public class PaymentProviderFactory : IPaymentProviderFactory
{
    private readonly IEnumerable<IPaymentProvider> _providers;
    private readonly ShopDbContext _context;
    private readonly IHostEnvironment _env;

    public PaymentProviderFactory(IEnumerable<IPaymentProvider> providers, ShopDbContext context, IHostEnvironment env)
    {
        _providers = providers;
        _context = context;
        _env = env;
    }

    public Result<IPaymentProvider> GetProvider(string providerName)
    {
        if (string.IsNullOrWhiteSpace(providerName))
        {
            return Error.Validation("Payment.ProviderRequired", "Payment provider name is required.");
        }

        var normalizedName = providerName.Trim();

        // 1. Direct code-registered providers (e.g. Zibal, ZarinPal, Fake)
        var codeProvider = _providers.FirstOrDefault(p =>
            string.Equals(p.ProviderName, normalizedName, StringComparison.OrdinalIgnoreCase));

        if (codeProvider is not null)
        {
            return Result.Success(codeProvider);
        }

        // 2. Dynamic gateways registered in DB
        var gateway = _context.PaymentGateways
            .AsNoTracking()
            .FirstOrDefault(g => g.Name.ToLower() == normalizedName.ToLower() && g.IsActive);

        if (gateway is not null)
        {
            // If the provider type matches a known provider (e.g. Zibal or ZarinPal)
            var underlying = _providers.FirstOrDefault(p =>
                string.Equals(p.ProviderName, gateway.ProviderType, StringComparison.OrdinalIgnoreCase));

            if (underlying is not null)
            {
                return Result.Success(underlying);
            }

            // Otherwise wrap in generic dynamic provider adapter
            return Result.Success<IPaymentProvider>(
                new GenericDynamicPaymentProvider(gateway.Name, gateway.DisplayName, gateway.Description));
        }

        // 3. Fallback: if caller passed an Iranian PSP name like "AsanPardakht" or "Sadad" directly
        return Result.Success<IPaymentProvider>(
            new GenericDynamicPaymentProvider(normalizedName, normalizedName));
    }

    public IReadOnlyList<PaymentProviderDto> GetAvailableProviders()
    {
        var list = new List<PaymentProviderDto>();

        // Active gateways configured by the operator are the source of truth for
        // sandbox/live labelling, so read them up front.
        var dbGateways = new List<PaymentGateway>();
        try
        {
            var allGateways = _context.PaymentGateways
                .Where(g => g.IsActive)
                .OrderBy(g => g.DisplayOrder)
                .ToList();
            
            foreach (var g in allGateways)
            {
                if (IsGatewayFullyConfigured(g))
                {
                    dbGateways.Add(g);
                }
            }
        }
        catch
        {
            // If the DB is not ready (e.g. during startup), fall back to code providers only.
        }

        // Registered code providers (e.g. Fake, ZarinPal, Zibal). The sandbox flag is
        // derived from the matching configured gateway so the storefront can label it.
        // Use the DB gateway's Name (not the code provider's ProviderName) as the provider identifier.
        foreach (var p in _providers)
        {
            // Skip Fake provider in production unless explicitly allowed
            var isFakeProvider = string.Equals(p.ProviderName, "Fake", StringComparison.OrdinalIgnoreCase);
            if (isFakeProvider && !_env.IsDevelopment() && !_env.IsEnvironment("Testing"))
            {
                continue; // Don't expose Fake provider in production
            }

            var matchingGateway = dbGateways.FirstOrDefault(g => 
                string.Equals(g.ProviderType, p.ProviderName, StringComparison.OrdinalIgnoreCase));
            
            var isSandbox = isFakeProvider 
                || (matchingGateway is not null && matchingGateway.IsSandbox);

            // Only include if there's a configured active gateway for this provider type.
            // This ensures Test/Sandbox gateway only appears when explicitly configured in admin panel.
            if (matchingGateway is not null)
            {
                list.Add(new PaymentProviderDto(
                    Name: matchingGateway.Name, // Use DB gateway name as the provider identifier
                    DisplayName: matchingGateway.DisplayName,
                    Description: matchingGateway.Description,
                    IsActive: matchingGateway.IsActive,
                    IsSandbox: matchingGateway.IsSandbox));
            }
        }

        // Additional active gateways configured in DB but not backed by a code provider
        foreach (var g in dbGateways)
        {
            if (!list.Any(item => string.Equals(item.Name, g.Name, StringComparison.OrdinalIgnoreCase)))
            {
                // Only include if there's a concrete provider implementation for this type
                var hasImplementation = _providers.Any(p => 
                    string.Equals(p.ProviderName, g.ProviderType, StringComparison.OrdinalIgnoreCase));
                
                if (hasImplementation)
                {
                    list.Add(new PaymentProviderDto(
                        Name: g.Name,
                        DisplayName: g.DisplayName,
                        Description: g.Description,
                        IsActive: g.IsActive,
                        IsSandbox: g.IsSandbox));
                }
            }
        }

        return list;
    }

    private static bool IsGatewayFullyConfigured(PaymentGateway gateway)
    {
        // Check required fields based on provider type
        if (string.IsNullOrWhiteSpace(gateway.MerchantId))
        {
            return false;
        }

        // Provider-specific required fields
        return gateway.ProviderType.ToLowerInvariant() switch
        {
            "zibal" => !string.IsNullOrWhiteSpace(gateway.MerchantId),
            "zarinpal" => !string.IsNullOrWhiteSpace(gateway.MerchantId), // MerchantId is the ZarinPal MerchantID
            "asanpardakht" => !string.IsNullOrWhiteSpace(gateway.ApiKey) && !string.IsNullOrWhiteSpace(gateway.MerchantId),
            "sadad" => !string.IsNullOrWhiteSpace(gateway.TerminalId) && !string.IsNullOrWhiteSpace(gateway.MerchantId),
            "saman" => !string.IsNullOrWhiteSpace(gateway.TerminalId) && !string.IsNullOrWhiteSpace(gateway.MerchantId),
            "mellat" => !string.IsNullOrWhiteSpace(gateway.TerminalId) && !string.IsNullOrWhiteSpace(gateway.Username) && !string.IsNullOrWhiteSpace(gateway.Password),
            "parsian" => !string.IsNullOrWhiteSpace(gateway.TerminalId) && !string.IsNullOrWhiteSpace(gateway.MerchantId),
            _ => true // Custom/unknown providers - require at least MerchantId
        };
    }
}

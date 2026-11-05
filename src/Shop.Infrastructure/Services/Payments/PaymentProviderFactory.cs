using Shop.Application.Common;
using Shop.Application.Modules.Payments;

namespace Shop.Infrastructure.Services.Payments;

public class PaymentProviderFactory : IPaymentProviderFactory
{
    private readonly IEnumerable<IPaymentProvider> _providers;

    public PaymentProviderFactory(IEnumerable<IPaymentProvider> providers)
    {
        _providers = providers;
    }

    public Result<IPaymentProvider> GetProvider(string providerName)
    {
        if (string.IsNullOrWhiteSpace(providerName))
        {
            return Error.Validation("Payment.ProviderRequired", "Payment provider name is required.");
        }

        var provider = _providers.FirstOrDefault(p =>
            string.Equals(p.ProviderName, providerName.Trim(), StringComparison.OrdinalIgnoreCase));

        if (provider is null)
        {
            return Error.NotFound(
                "Payment.ProviderNotFound",
                $"Payment provider '{providerName}' is not registered or supported.");
        }

        return Result.Success(provider);
    }

    public IReadOnlyList<PaymentProviderDto> GetAvailableProviders()
    {
        return _providers.Select(p => new PaymentProviderDto(
            Name: p.ProviderName,
            DisplayName: p.DisplayName,
            Description: p.Description,
            IsActive: true)).ToList();
    }
}

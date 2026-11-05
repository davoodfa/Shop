using Shop.Application.Common;

namespace Shop.Application.Modules.Pricing;

public interface IPricingService
{
    // Calculation (Backend-only authority)
    Task<Result<CalculatedPriceDto>> CalculatePriceAsync(Guid productVariantId, CancellationToken cancellationToken = default);
    Task<Result<IReadOnlyList<CalculatedPriceDto>>> CalculateBatchPricesAsync(IEnumerable<Guid> productVariantIds, CancellationToken cancellationToken = default);

    // Tax Rules
    Task<Result<IReadOnlyList<TaxRuleDto>>> GetTaxRulesAsync(bool includeInactive = false, CancellationToken cancellationToken = default);
    Task<Result<TaxRuleDto>> GetTaxRuleByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Result<TaxRuleDto>> CreateTaxRuleAsync(CreateTaxRuleRequestDto request, CancellationToken cancellationToken = default);
    Task<Result<TaxRuleDto>> UpdateTaxRuleAsync(Guid id, UpdateTaxRuleRequestDto request, CancellationToken cancellationToken = default);
    Task<Result> DeleteTaxRuleAsync(Guid id, CancellationToken cancellationToken = default);

    // Price Rules / Scheduled Pricing
    Task<Result<IReadOnlyList<PriceRuleDto>>> GetPriceRulesAsync(CancellationToken cancellationToken = default);
    Task<Result<PriceRuleDto>> GetPriceRuleByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Result<PriceRuleDto>> CreatePriceRuleAsync(CreatePriceRuleRequestDto request, CancellationToken cancellationToken = default);
    Task<Result<PriceRuleDto>> UpdatePriceRuleAsync(Guid id, UpdatePriceRuleRequestDto request, CancellationToken cancellationToken = default);
    Task<Result> DeletePriceRuleAsync(Guid id, CancellationToken cancellationToken = default);
}

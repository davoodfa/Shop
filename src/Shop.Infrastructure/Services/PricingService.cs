using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Shop.Application.Common;
using Shop.Application.Modules.Bootstrap;
using Shop.Application.Modules.Pricing;
using Shop.Domain.Modules.Pricing;
using Shop.Infrastructure.Persistence;

namespace Shop.Infrastructure.Services;

public class PricingService : IPricingService
{
    private readonly ShopDbContext _context;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly string _storeCurrency;
    private const string DefaultCurrency = "USD";
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    public PricingService(ShopDbContext context, IDateTimeProvider dateTimeProvider, IConfiguration? configuration = null)
    {
        _context = context;
        _dateTimeProvider = dateTimeProvider;
        _storeCurrency = configuration?["Store:Currency"] ?? DefaultCurrency;
    }

    private async Task<string> ResolveActiveCurrencyAsync(CancellationToken cancellationToken)
    {
        try
        {
            var settingsJson = await _context.StoreBootstrapStates
                .AsNoTracking()
                .OrderByDescending(s => s.CreatedAtUtc)
                .Select(s => s.StoreSettingsJson)
                .FirstOrDefaultAsync(cancellationToken);

            if (!string.IsNullOrWhiteSpace(settingsJson))
            {
                var settings = JsonSerializer.Deserialize<StoreSettingsDto>(settingsJson, JsonOptions);
                if (!string.IsNullOrWhiteSpace(settings?.Financial?.Currency))
                {
                    return settings.Financial.Currency.Trim().ToUpperInvariant();
                }
            }
        }
        catch
        {
            // Fallback safely if StoreBootstrapStates is unavailable in isolated tests
        }

        return _storeCurrency;
    }

    public async Task<Result<CalculatedPriceDto>> CalculatePriceAsync(Guid productVariantId, CancellationToken cancellationToken = default)
    {
        var variant = await _context.ProductVariants
            .AsNoTracking()
            .Include(v => v.Product)
            .FirstOrDefaultAsync(v => v.Id == productVariantId, cancellationToken);

        if (variant is null)
        {
            return Error.NotFound("Pricing.VariantNotFound", $"Product variant with id '{productVariantId}' was not found.");
        }

        var now = _dateTimeProvider.UtcNow;
        var basePrice = variant.Price > 0 ? variant.Price : variant.Product.BasePrice;

        // 1. Fetch effective price rules (matching variant, product, or store-wide)
        var priceRules = await _context.PriceRules
            .AsNoTracking()
            .Where(r => r.IsActive &&
                        (r.ProductVariantId == productVariantId ||
                         r.ProductId == variant.ProductId ||
                         (r.ProductVariantId == null && r.ProductId == null)))
            .ToListAsync(cancellationToken);

        var effectiveRule = priceRules
            .Where(r => r.IsEffectiveAt(now))
            .OrderByDescending(r => r.Priority)
            .ThenByDescending(r => r.CalculateDiscount(basePrice))
            .FirstOrDefault();

        decimal discountAmount = 0m;
        string? appliedRuleName = null;
        decimal? salePrice = null;

        if (effectiveRule is not null)
        {
            discountAmount = effectiveRule.CalculateDiscount(basePrice);
            if (discountAmount > 0)
            {
                appliedRuleName = effectiveRule.Name;
                salePrice = basePrice - discountAmount;
            }
        }
        else if (variant.CompareAtPrice.HasValue && variant.CompareAtPrice.Value > variant.Price)
        {
            // CompareAtPrice on variant represents standard strike-through price
            basePrice = variant.CompareAtPrice.Value;
            salePrice = variant.Price;
            discountAmount = basePrice - salePrice.Value;
            appliedRuleName = "Standard Sale Price";
        }

        var priceBeforeTax = Math.Max(0m, basePrice - discountAmount);

        // 2. Fetch default active tax rule
        var taxRule = await _context.TaxRules
            .AsNoTracking()
            .Where(t => t.IsActive)
            .OrderByDescending(t => t.IsDefault)
            .FirstOrDefaultAsync(cancellationToken);

        decimal taxAmount = 0m;
        decimal taxRate = 0m;
        string? appliedTaxRuleName = null;

        if (taxRule is not null)
        {
            taxAmount = taxRule.CalculateTax(priceBeforeTax);
            taxRate = taxRule.RatePercentage;
            appliedTaxRuleName = taxRule.Name;
        }

        var finalPrice = priceBeforeTax + taxAmount;
        var activeCurrency = await ResolveActiveCurrencyAsync(cancellationToken);

        var calculation = new CalculatedPriceDto(
            ProductVariantId: productVariantId,
            BasePrice: Math.Round(basePrice, 2, MidpointRounding.AwayFromZero),
            SalePrice: salePrice.HasValue ? Math.Round(salePrice.Value, 2, MidpointRounding.AwayFromZero) : null,
            DiscountAmount: Math.Round(discountAmount, 2, MidpointRounding.AwayFromZero),
            PriceBeforeTax: Math.Round(priceBeforeTax, 2, MidpointRounding.AwayFromZero),
            TaxAmount: Math.Round(taxAmount, 2, MidpointRounding.AwayFromZero),
            TaxRatePercentage: taxRate,
            FinalPrice: Math.Round(finalPrice, 2, MidpointRounding.AwayFromZero),
            Currency: activeCurrency,
            AppliedRuleName: appliedRuleName,
            AppliedTaxRuleName: appliedTaxRuleName);

        return Result<CalculatedPriceDto>.Success(calculation);
    }

    public async Task<Result<IReadOnlyList<CalculatedPriceDto>>> CalculateBatchPricesAsync(IEnumerable<Guid> productVariantIds, CancellationToken cancellationToken = default)
    {
        var resultList = new List<CalculatedPriceDto>();
        foreach (var id in productVariantIds.Distinct())
        {
            var priceResult = await CalculatePriceAsync(id, cancellationToken);
            if (priceResult.IsSuccess)
            {
                resultList.Add(priceResult.Value);
            }
        }

        return Result.Success<IReadOnlyList<CalculatedPriceDto>>(resultList);
    }

    #region Tax Rules
    public async Task<Result<IReadOnlyList<TaxRuleDto>>> GetTaxRulesAsync(bool includeInactive = false, CancellationToken cancellationToken = default)
    {
        var query = _context.TaxRules.AsNoTracking();
        if (!includeInactive)
        {
            query = query.Where(t => t.IsActive);
        }

        var rules = await query
            .OrderByDescending(t => t.IsDefault)
            .ThenBy(t => t.Name)
            .Select(t => new TaxRuleDto(t.Id, t.Name, t.RatePercentage, t.IsActive, t.IsDefault))
            .ToListAsync(cancellationToken);

        return Result.Success<IReadOnlyList<TaxRuleDto>>(rules);
    }

    public async Task<Result<TaxRuleDto>> GetTaxRuleByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var rule = await _context.TaxRules
            .AsNoTracking()
            .Where(t => t.Id == id)
            .Select(t => new TaxRuleDto(t.Id, t.Name, t.RatePercentage, t.IsActive, t.IsDefault))
            .FirstOrDefaultAsync(cancellationToken);

        if (rule is null)
        {
            return Error.NotFound("TaxRule.NotFound", $"Tax rule with id '{id}' was not found.");
        }

        return Result<TaxRuleDto>.Success(rule);
    }

    public async Task<Result<TaxRuleDto>> CreateTaxRuleAsync(CreateTaxRuleRequestDto request, CancellationToken cancellationToken = default)
    {
        if (request.IsDefault)
        {
            var currentDefaults = await _context.TaxRules.Where(t => t.IsDefault).ToListAsync(cancellationToken);
            foreach (var d in currentDefaults) d.SetDefault(false);
        }

        var taxRule = TaxRule.Create(request.Name, request.RatePercentage, request.IsDefault);
        _context.TaxRules.Add(taxRule);
        await _context.SaveChangesAsync(cancellationToken);

        return await GetTaxRuleByIdAsync(taxRule.Id, cancellationToken);
    }

    public async Task<Result<TaxRuleDto>> UpdateTaxRuleAsync(Guid id, UpdateTaxRuleRequestDto request, CancellationToken cancellationToken = default)
    {
        var taxRule = await _context.TaxRules.FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
        if (taxRule is null)
        {
            return Error.NotFound("TaxRule.NotFound", $"Tax rule with id '{id}' was not found.");
        }

        if (request.IsDefault && !taxRule.IsDefault)
        {
            var currentDefaults = await _context.TaxRules.Where(t => t.IsDefault && t.Id != id).ToListAsync(cancellationToken);
            foreach (var d in currentDefaults) d.SetDefault(false);
        }

        taxRule.Update(request.Name, request.RatePercentage, request.IsDefault);
        taxRule.SetActive(request.IsActive);

        await _context.SaveChangesAsync(cancellationToken);
        return await GetTaxRuleByIdAsync(taxRule.Id, cancellationToken);
    }

    public async Task<Result> DeleteTaxRuleAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var taxRule = await _context.TaxRules.FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
        if (taxRule is null)
        {
            return Error.NotFound("TaxRule.NotFound", $"Tax rule with id '{id}' was not found.");
        }

        _context.TaxRules.Remove(taxRule);
        await _context.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
    #endregion

    #region Price Rules
    public async Task<Result<IReadOnlyList<PriceRuleDto>>> GetPriceRulesAsync(CancellationToken cancellationToken = default)
    {
        var rules = await _context.PriceRules
            .AsNoTracking()
            .OrderByDescending(p => p.Priority)
            .ThenByDescending(p => p.CreatedAtUtc)
            .Select(p => new PriceRuleDto(
                p.Id,
                p.Name,
                p.ProductVariantId,
                p.ProductId,
                p.DiscountType,
                p.DiscountValue,
                p.SpecialPrice,
                p.StartDateUtc,
                p.EndDateUtc,
                p.Priority,
                p.IsActive))
            .ToListAsync(cancellationToken);

        return Result.Success<IReadOnlyList<PriceRuleDto>>(rules);
    }

    public async Task<Result<PriceRuleDto>> GetPriceRuleByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var rule = await _context.PriceRules
            .AsNoTracking()
            .Where(p => p.Id == id)
            .Select(p => new PriceRuleDto(
                p.Id,
                p.Name,
                p.ProductVariantId,
                p.ProductId,
                p.DiscountType,
                p.DiscountValue,
                p.SpecialPrice,
                p.StartDateUtc,
                p.EndDateUtc,
                p.Priority,
                p.IsActive))
            .FirstOrDefaultAsync(cancellationToken);

        if (rule is null)
        {
            return Error.NotFound("PriceRule.NotFound", $"Price rule with id '{id}' was not found.");
        }

        return Result<PriceRuleDto>.Success(rule);
    }

    public async Task<Result<PriceRuleDto>> CreatePriceRuleAsync(CreatePriceRuleRequestDto request, CancellationToken cancellationToken = default)
    {
        var priceRule = PriceRule.Create(
            request.Name,
            request.ProductVariantId,
            request.ProductId,
            request.DiscountType,
            request.DiscountValue,
            request.SpecialPrice,
            request.StartDateUtc,
            request.EndDateUtc,
            request.Priority);

        _context.PriceRules.Add(priceRule);
        await _context.SaveChangesAsync(cancellationToken);

        return await GetPriceRuleByIdAsync(priceRule.Id, cancellationToken);
    }

    public async Task<Result<PriceRuleDto>> UpdatePriceRuleAsync(Guid id, UpdatePriceRuleRequestDto request, CancellationToken cancellationToken = default)
    {
        var priceRule = await _context.PriceRules.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (priceRule is null)
        {
            return Error.NotFound("PriceRule.NotFound", $"Price rule with id '{id}' was not found.");
        }

        priceRule.Update(
            request.Name,
            request.ProductVariantId,
            request.ProductId,
            request.DiscountType,
            request.DiscountValue,
            request.SpecialPrice,
            request.StartDateUtc,
            request.EndDateUtc,
            request.Priority,
            request.IsActive);

        await _context.SaveChangesAsync(cancellationToken);
        return await GetPriceRuleByIdAsync(priceRule.Id, cancellationToken);
    }

    public async Task<Result> DeletePriceRuleAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var priceRule = await _context.PriceRules.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (priceRule is null)
        {
            return Error.NotFound("PriceRule.NotFound", $"Price rule with id '{id}' was not found.");
        }

        _context.PriceRules.Remove(priceRule);
        await _context.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
    #endregion
}

using Shop.Domain.Modules.Pricing;

namespace Shop.Application.Modules.Pricing;

public record CalculatedPriceDto(
    Guid ProductVariantId,
    decimal BasePrice,
    decimal? SalePrice,
    decimal DiscountAmount,
    decimal PriceBeforeTax,
    decimal TaxAmount,
    decimal TaxRatePercentage,
    decimal FinalPrice,
    string Currency,
    string? AppliedRuleName,
    string? AppliedTaxRuleName);

public record TaxRuleDto(
    Guid Id,
    string Name,
    decimal RatePercentage,
    bool IsActive,
    bool IsDefault);

public record CreateTaxRuleRequestDto(
    string Name,
    decimal RatePercentage,
    bool IsDefault = false);

public record UpdateTaxRuleRequestDto(
    string Name,
    decimal RatePercentage,
    bool IsDefault,
    bool IsActive);

public record PriceRuleDto(
    Guid Id,
    string Name,
    Guid? ProductVariantId,
    Guid? ProductId,
    DiscountType DiscountType,
    decimal DiscountValue,
    decimal? SpecialPrice,
    DateTime? StartDateUtc,
    DateTime? EndDateUtc,
    int Priority,
    bool IsActive);

public record CreatePriceRuleRequestDto(
    string Name,
    Guid? ProductVariantId = null,
    Guid? ProductId = null,
    DiscountType DiscountType = DiscountType.Percentage,
    decimal DiscountValue = 0m,
    decimal? SpecialPrice = null,
    DateTime? StartDateUtc = null,
    DateTime? EndDateUtc = null,
    int Priority = 0);

public record UpdatePriceRuleRequestDto(
    string Name,
    Guid? ProductVariantId,
    Guid? ProductId,
    DiscountType DiscountType,
    decimal DiscountValue,
    decimal? SpecialPrice,
    DateTime? StartDateUtc,
    DateTime? EndDateUtc,
    int Priority,
    bool IsActive);

using Shop.Domain.Modules.Bootstrap;

namespace Shop.Application.Modules.Bootstrap;

public record StoreSetupStatusDto(
    StoreSetupStatus SetupStatus,
    string SetupStatusDescription,
    int ActiveStep,
    List<int> CompletedSteps,
    StoreSettingsDto? Settings,
    bool IsReadyForPublication,
    List<string> MissingRequirements
);

public record StoreSettingsDto(
    StoreIdentityConfig? Identity,
    StoreFinancialConfig? Financial,
    StoreInventoryConfig? Inventory,
    StoreShippingConfig? Shipping,
    StorePaymentConfig? Payment,
    StoreHomepageConfig? Homepage,
    StoreSeoConfig? Seo
);

public record StoreIdentityConfig(
    string StoreName,
    string? Description,
    string? LogoUrl,
    string? FaviconUrl,
    string? ContactPhone,
    string? ContactEmail,
    string? Address,
    string? Domain,
    string? TopAnnouncementText = null,
    string? ProductDeliveryText = null
);

public record StoreFinancialConfig(
    string Currency, // "TOMAN" or "IRR"
    string DisplayCurrencyUnit, // "تومان" or "ریال"
    string InternalCurrencyUnit, // "TOMAN"
    int CurrencyPrecision, // 0 for تومان
    decimal VatRatePercentage, // e.g. 9 or 10
    bool PricesIncludeVat
);

public record StoreInventoryConfig(
    string DefaultWarehouseName,
    string DefaultWarehouseCode,
    int DefaultLowStockThreshold,
    bool NotifyOnLowStock
);

public record StoreShippingConfig(
    string PrimaryMethodName,
    decimal PrimaryMethodCost,
    decimal? FreeShippingThreshold,
    int EstimatedDays
);

public record StorePaymentConfig(
    string Provider, // "Zibal", "ZarinPal", "Sadad", "AsanPardakht", "Saman", "Mellat", "Parsian", "Manual"
    string MerchantId,
    bool IsSandbox,
    bool IsActive,
    string? TerminalId = null,
    string? ApiKey = null,
    string? DisplayName = null
);

public record StoreHomepageConfig(
    string HeroTitle,
    string? HeroSubtitle,
    string? HeroBannerUrl,
    List<string>? FeaturedCategorySlugs
);

public record StoreSeoConfig(
    string SiteTitle,
    string? MetaDescription,
    string? DefaultKeywords,
    string? CanonicalDomain
);

public record CategoryTemplateItem(
    string Name,
    string Slug,
    string Description,
    List<CategoryTemplateItem>? Children = null
);

public record StarterCategoriesRequest(
    string TemplateGroup // "grocery", "digital", "fashion", "general"
);

public record PublicStoreSettingsDto(
    string StoreName,
    string? Description,
    string? LogoUrl,
    string? FaviconUrl,
    string? ContactPhone,
    string? ContactEmail,
    string? Address,
    string? Domain,
    string Currency,
    string DisplayCurrencyUnit,
    decimal VatRatePercentage,
    bool PricesIncludeVat,
    string? HeroTitle,
    string? HeroSubtitle,
    string? HeroBannerUrl,
    string? SiteTitle,
    string? MetaDescription,
    string? DefaultKeywords,
    string? CanonicalDomain,
    bool IsStorePublished,
    string? TopAnnouncementText = null,
    string? ProductDeliveryText = null
);

using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Shop.Application.Modules.Bootstrap;
using Shop.Domain.Common;
using Shop.Domain.Modules.Bootstrap;
using Shop.Domain.Modules.Catalog;
using Shop.Domain.Modules.Cms;
using Shop.Domain.Modules.Inventory;
using Shop.Domain.Modules.Payments;
using Shop.Domain.Modules.Pricing;
using Shop.Domain.Modules.Seo;
using Shop.Domain.Modules.Shipping;
using Shop.Infrastructure.Persistence;

namespace Shop.Infrastructure.Services;

public class StoreSetupService : IStoreSetupService
{
    private const string PlaceholderMerchantId = "00000000-0000-0000-0000-000000000000";
    private const string DefaultHeroBannerUrl = "/uploads/banners/banner-hero-fresh.webp";
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };
    private readonly ShopDbContext _context;
    private readonly ILogger<StoreSetupService> _logger;

    public StoreSetupService(ShopDbContext context, ILogger<StoreSetupService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<StoreSetupStatusDto> GetSetupStatusAsync(CancellationToken cancellationToken = default)
    {
        var bootstrap = await _context.StoreBootstrapStates
            .OrderByDescending(s => s.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

        if (bootstrap is null)
        {
            bootstrap = StoreBootstrapState.Initialize();
            _context.StoreBootstrapStates.Add(bootstrap);
            await _context.SaveChangesAsync(cancellationToken);
        }

        var completedSteps = JsonSerializer.Deserialize<List<int>>(bootstrap.CompletedStepsJson, JsonOptions) ?? new List<int>();
        var settings = DeserializeSettings(bootstrap.StoreSettingsJson);

        var missing = await EvaluateMissingRequirementsAsync(bootstrap, settings, cancellationToken);
        var isReady = missing.Count == 0;

        var statusDesc = bootstrap.SetupStatus switch
        {
            StoreSetupStatus.NotStarted => "ویزارد راه‌اندازی فروشگاه آغاز نشده است",
            StoreSetupStatus.InProgress => "در حال تکمیل مراحل راه‌اندازی فروشگاه",
            StoreSetupStatus.ReadyForReview => "تمامی مراحل تکمیل شده و آماده انتشار رسمی است",
            StoreSetupStatus.Published => "فروشگاه با موفقیت منتشر شده است",
            _ => "نامشخص"
        };

        return new StoreSetupStatusDto(
            SetupStatus: bootstrap.SetupStatus,
            SetupStatusDescription: statusDesc,
            ActiveStep: bootstrap.ActiveStep,
            CompletedSteps: completedSteps,
            Settings: settings,
            IsReadyForPublication: isReady,
            MissingRequirements: missing
        );
    }

    public async Task<StoreSetupStatusDto> SaveStepDataAsync(int stepNumber, JsonElement stepData, string adminUserId, CancellationToken cancellationToken = default)
    {
        var bootstrap = await _context.StoreBootstrapStates
            .OrderByDescending(s => s.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

        if (bootstrap is null)
        {
            bootstrap = StoreBootstrapState.Initialize();
            _context.StoreBootstrapStates.Add(bootstrap);
        }

        var completedSteps = JsonSerializer.Deserialize<List<int>>(bootstrap.CompletedStepsJson, JsonOptions) ?? new List<int>();
        var currentSettings = DeserializeSettings(bootstrap.StoreSettingsJson)
            ?? new StoreSettingsDto(null, null, null, null, null, null, null);

        switch (stepNumber)
        {
            case 1:
                var idConfig = JsonSerializer.Deserialize<StoreIdentityConfig>(stepData.GetRawText(), JsonOptions);
                if (idConfig is null || string.IsNullOrWhiteSpace(idConfig.StoreName))
                    throw new ArgumentException("نام فروشگاه الزامی است.");
                currentSettings = currentSettings with
                {
                    Identity = idConfig with
                    {
                        TopAnnouncementText = idConfig.TopAnnouncementText ?? currentSettings.Identity?.TopAnnouncementText,
                        ProductDeliveryText = idConfig.ProductDeliveryText ?? currentSettings.Identity?.ProductDeliveryText
                    }
                };
                break;

            case 2:
                var finConfig = JsonSerializer.Deserialize<StoreFinancialConfig>(stepData.GetRawText(), JsonOptions);
                if (finConfig is null || string.IsNullOrWhiteSpace(finConfig.Currency))
                    throw new ArgumentException("واحد پولی (تومان یا ریال) الزامی است.");
                var normalizedCurrency = finConfig.Currency.Trim().ToUpperInvariant();
                if (normalizedCurrency != "TOMAN" && normalizedCurrency != "IRR")
                    throw new ArgumentException("واحد پولی باید TOMAN یا IRR باشد.");
                if (finConfig.VatRatePercentage < 0 || finConfig.VatRatePercentage > 100)
                    throw new ArgumentException("نرخ مالیات بر ارزش افزوده باید بین ۰ تا ۱۰۰ درصد باشد.");

                finConfig = finConfig with
                {
                    Currency = normalizedCurrency,
                    DisplayCurrencyUnit = normalizedCurrency == "TOMAN" ? "تومان" : "ریال",
                    InternalCurrencyUnit = normalizedCurrency
                };

                await SyncTaxRuleAsync(finConfig, cancellationToken);
                currentSettings = currentSettings with { Financial = finConfig };
                break;

            case 3:
                var hasAnyCategory = await _context.Categories
                    .AnyAsync(c => c.IsActive && c.DataOrigin != DataOrigin.DemoSeed, cancellationToken);
                if (!hasAnyCategory)
                {
                    throw new ArgumentException("لطفاً ابتدا حداقل یک دسته‌بندی از طریق الگوهای آماده، فایل CSV یا بخش دسته‌بندی‌ها ایجاد نمایید.");
                }
                break;

            case 4:
                var invConfig = JsonSerializer.Deserialize<StoreInventoryConfig>(stepData.GetRawText(), JsonOptions);
                if (invConfig is null || string.IsNullOrWhiteSpace(invConfig.DefaultWarehouseName) || string.IsNullOrWhiteSpace(invConfig.DefaultWarehouseCode))
                    throw new ArgumentException("نام و کد انبار پیش‌فرض الزامی است.");
                if (invConfig.DefaultLowStockThreshold < 0)
                    throw new ArgumentException("آستانه هشدار موجودی نمی‌تواند منفی باشد.");

                await SyncDefaultWarehouseAsync(invConfig, currentSettings.Inventory?.DefaultWarehouseCode, cancellationToken);
                currentSettings = currentSettings with { Inventory = invConfig };
                break;

            case 5:
                var shipConfig = JsonSerializer.Deserialize<StoreShippingConfig>(stepData.GetRawText(), JsonOptions);
                if (shipConfig is null || string.IsNullOrWhiteSpace(shipConfig.PrimaryMethodName))
                    throw new ArgumentException("نام شیوه ارسال اصلی الزامی است.");
                if (shipConfig.PrimaryMethodCost < 0)
                    throw new ArgumentException("هزینه ارسال نمی‌تواند منفی باشد.");

                await SyncPrimaryShippingMethodAsync(shipConfig, currentSettings.Shipping?.PrimaryMethodName, cancellationToken);
                currentSettings = currentSettings with { Shipping = shipConfig };
                break;

            case 6:
                var payConfig = JsonSerializer.Deserialize<StorePaymentConfig>(stepData.GetRawText(), JsonOptions);
                if (payConfig is null || string.IsNullOrWhiteSpace(payConfig.Provider))
                    throw new ArgumentException("انتخاب ارائه‌دهنده درگاه پرداخت الزامی است.");
                if (!IsValidMerchantId(payConfig.MerchantId))
                    throw new ArgumentException("لطفاً شناسه پذیرنده (Merchant ID) معتبر و غیرپیش‌فرض وارد نمایید.");
                if (string.Equals(payConfig.Provider, "Sadad", StringComparison.OrdinalIgnoreCase) && string.IsNullOrWhiteSpace(payConfig.TerminalId))
                    throw new ArgumentException("برای درگاه سداد وارد کردن شماره ترمینال (TerminalId) الزامی است.");
                if (string.Equals(payConfig.Provider, "AsanPardakht", StringComparison.OrdinalIgnoreCase) && string.IsNullOrWhiteSpace(payConfig.ApiKey))
                    throw new ArgumentException("برای درگاه آسان‌پرداخت وارد کردن کلید API الزامی است.");

                await SyncPaymentGatewayAsync(payConfig, cancellationToken);
                currentSettings = currentSettings with { Payment = payConfig };
                break;

            case 7:
                var homeConfig = JsonSerializer.Deserialize<StoreHomepageConfig>(stepData.GetRawText(), JsonOptions);
                if (homeConfig is null || string.IsNullOrWhiteSpace(homeConfig.HeroTitle))
                    throw new ArgumentException("تیتر بنر اصلی صفحه اول الزامی است.");

                var sanitizedBannerUrl = string.IsNullOrWhiteSpace(homeConfig.HeroBannerUrl) ||
                    homeConfig.HeroBannerUrl.Equals("/uploads/banners/hero-default.svg", StringComparison.OrdinalIgnoreCase)
                    ? DefaultHeroBannerUrl
                    : homeConfig.HeroBannerUrl.Trim();
                homeConfig = homeConfig with { HeroBannerUrl = sanitizedBannerUrl };

                await SyncHomepageCmsAsync(homeConfig, cancellationToken);
                currentSettings = currentSettings with { Homepage = homeConfig };
                break;

            case 8:
                var seoConfig = JsonSerializer.Deserialize<StoreSeoConfig>(stepData.GetRawText(), JsonOptions);
                if (seoConfig is null || string.IsNullOrWhiteSpace(seoConfig.SiteTitle))
                    throw new ArgumentException("عنوان سئو سایت (Site Title) الزامی است.");

                await SyncSeoMetadataAsync(seoConfig, cancellationToken);
                currentSettings = currentSettings with { Seo = seoConfig };
                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(stepNumber), "شماره گام نامعتبر است (۱ تا ۸).");
        }

        if (!completedSteps.Contains(stepNumber))
        {
            completedSteps.Add(stepNumber);
            completedSteps.Sort();
        }

        var updatedSettingsJson = JsonSerializer.Serialize(currentSettings);
        var updatedStepsJson = JsonSerializer.Serialize(completedSteps);
        var nextStep = Math.Min(8, stepNumber + 1);

        // Save progress first so readiness checks reflect synced entities
        bootstrap.UpdateSetupProgress(nextStep, updatedStepsJson, updatedSettingsJson, bootstrap.SetupStatus);
        await _context.SaveChangesAsync(cancellationToken);

        var missing = await EvaluateMissingRequirementsAsync(bootstrap, currentSettings, cancellationToken);
        var newStatus = bootstrap.SetupStatus == StoreSetupStatus.Published
            ? StoreSetupStatus.Published
            : (missing.Count == 0 && completedSteps.Count >= 7 ? StoreSetupStatus.ReadyForReview : StoreSetupStatus.InProgress);

        if (bootstrap.SetupStatus != newStatus)
        {
            bootstrap.UpdateSetupProgress(nextStep, updatedStepsJson, updatedSettingsJson, newStatus);
            await _context.SaveChangesAsync(cancellationToken);
        }

        _logger.LogInformation("Saved store setup step {Step} by administrator {AdminId}.", stepNumber, adminUserId);

        return await GetSetupStatusAsync(cancellationToken);
    }

    public async Task<int> CreateStarterCategoriesAsync(string templateGroup, string adminUserId, CancellationToken cancellationToken = default)
    {
        var templates = GetStarterCategoryTemplates(templateGroup);
        int createdCount = 0;

        foreach (var t in templates)
        {
            var parent = await _context.Categories.FirstOrDefaultAsync(c => c.Slug == t.Slug, cancellationToken);
            if (parent is null)
            {
                parent = Category.Create(t.Name, t.Slug, t.Description, null, null, createdCount + 1);
                parent.SetProvenance(DataOrigin.Administrator);
                _context.Categories.Add(parent);
                createdCount++;
            }

            if (t.Children != null)
            {
                foreach (var ch in t.Children)
                {
                    if (!await _context.Categories.AnyAsync(c => c.Slug == ch.Slug, cancellationToken))
                    {
                        var sub = Category.Create(ch.Name, ch.Slug, ch.Description, null, parent.Id, createdCount + 1);
                        sub.SetProvenance(DataOrigin.Administrator);
                        _context.Categories.Add(sub);
                        createdCount++;
                    }
                }
            }
        }

        await _context.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Created {Count} starter categories for group '{Group}'.", createdCount, templateGroup);
        return createdCount;
    }

    public async Task<int> ImportCatalogCsvAsync(Stream fileStream, string adminUserId, CancellationToken cancellationToken = default)
    {
        using var reader = new StreamReader(fileStream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        string? header = await reader.ReadLineAsync(cancellationToken);
        if (header is null) return 0;

        var defaultWarehouse = await _context.Warehouses
            .Where(w => w.IsActive)
            .OrderByDescending(w => w.IsDefault)
            .FirstOrDefaultAsync(cancellationToken);

        var existingCatList = await _context.Categories.ToListAsync(cancellationToken);
        var categoryByName = existingCatList
            .GroupBy(c => c.Name, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);
        var usedCatSlugs = new HashSet<string>(existingCatList.Select(c => c.Slug), StringComparer.OrdinalIgnoreCase);

        var existingProductSlugs = new HashSet<string>(
            await _context.Products.Select(p => p.Slug).ToListAsync(cancellationToken),
            StringComparer.OrdinalIgnoreCase);
        var existingSkus = new HashSet<string>(
            await _context.ProductVariants.Select(v => v.Sku).ToListAsync(cancellationToken),
            StringComparer.OrdinalIgnoreCase);

        int imported = 0;
        string? line;
        while ((line = await reader.ReadLineAsync(cancellationToken)) != null)
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            var parts = ParseCsvLine(line);
            if (parts.Count < 3) continue;

            var name = parts[0].Trim();
            var rawSlug = parts[1].Trim().ToLowerInvariant();
            var slug = NormalizeSlug(rawSlug, name);
            if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(slug)) continue;
            if (!decimal.TryParse(parts[2].Trim(), out var price) || price < 0) continue;

            var sku = (parts.Count > 3 && !string.IsNullOrWhiteSpace(parts[3])
                ? parts[3].Trim()
                : $"SKU-{slug.ToUpperInvariant()}").ToUpperInvariant();
            if (sku.Length > 100) sku = sku[..100];

            var categoryName = parts.Count > 4 && !string.IsNullOrWhiteSpace(parts[4]) ? parts[4].Trim() : "عمومی";
            int initialStock = 0;
            if (parts.Count > 5 && int.TryParse(parts[5].Trim(), out var parsedStock) && parsedStock >= 0)
            {
                initialStock = parsedStock;
            }

            if (existingProductSlugs.Contains(slug) || existingSkus.Contains(sku))
            {
                continue;
            }

            if (!categoryByName.TryGetValue(categoryName, out var cat))
            {
                var catSlug = GenerateUniqueCategorySlug(categoryName, usedCatSlugs);
                cat = Category.Create(categoryName, catSlug, $"دسته‌بندی {categoryName}");
                cat.SetProvenance(DataOrigin.Administrator);
                _context.Categories.Add(cat);
                categoryByName[categoryName] = cat;
                usedCatSlugs.Add(catSlug);
            }

            var prod = Product.Create(name, slug, price, $"توضیح کوتاه {name}", $"توضیحات کامل برای {name}");
            prod.SetProvenance(DataOrigin.Administrator);
            prod.AddCategory(cat.Id, isPrimary: true);
            prod.AddVariant(sku, price);
            prod.Publish();

            foreach (var v in prod.Variants)
            {
                v.SetProvenance(DataOrigin.Administrator);
                if (defaultWarehouse is not null && initialStock > 0)
                {
                    var stockItem = StockItem.Create(v.Id, defaultWarehouse.Id, v.Sku, initialStock, reorderPoint: 5);
                    _context.StockItems.Add(stockItem);
                }
            }

            _context.Products.Add(prod);
            existingProductSlugs.Add(slug);
            existingSkus.Add(sku);
            imported++;
        }

        await _context.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Imported {Count} products from CSV catalog by admin {AdminId}.", imported, adminUserId);
        return imported;
    }

    public async Task<bool> PublishStoreAsync(string adminUserId, CancellationToken cancellationToken = default)
    {
        var status = await GetSetupStatusAsync(cancellationToken);
        if (!status.IsReadyForPublication)
        {
            throw new InvalidOperationException($"فروشگاه برای انتشار آماده نیست. موارد ناقص: {string.Join("، ", status.MissingRequirements)}");
        }

        var bootstrap = await _context.StoreBootstrapStates
            .OrderByDescending(s => s.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

        if (bootstrap is null)
        {
            bootstrap = StoreBootstrapState.Initialize();
            _context.StoreBootstrapStates.Add(bootstrap);
        }

        bootstrap.PublishCustomStore(adminUserId);
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Store successfully published as CustomStore by admin {AdminId}.", adminUserId);
        return true;
    }

    public async Task<PublicStoreSettingsDto> GetPublicSettingsAsync(CancellationToken cancellationToken = default)
    {
        var bootstrap = await _context.StoreBootstrapStates
            .AsNoTracking()
            .OrderByDescending(s => s.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

        var settings = DeserializeSettings(bootstrap?.StoreSettingsJson);
        var isDemo = bootstrap?.Status == BootstrapStatus.DemoSeeded;
        var isPublished = bootstrap?.Status == BootstrapStatus.CustomStore || bootstrap?.SetupStatus == StoreSetupStatus.Published;

        var defaultStoreName = isDemo ? "هایپر پروتئین طبیعت" : "فروشگاه اینترنتی";
        var storeName = !string.IsNullOrWhiteSpace(settings?.Identity?.StoreName)
            ? settings.Identity.StoreName
            : defaultStoreName;

        var currency = !string.IsNullOrWhiteSpace(settings?.Financial?.Currency)
            ? settings.Financial.Currency.Trim().ToUpperInvariant()
            : "TOMAN";
        var displayUnit = !string.IsNullOrWhiteSpace(settings?.Financial?.DisplayCurrencyUnit)
            ? settings.Financial.DisplayCurrencyUnit
            : (currency == "IRR" ? "ریال" : "تومان");

        return new PublicStoreSettingsDto(
            StoreName: storeName,
            Description: settings?.Identity?.Description ?? (isDemo ? "فروشگاه آنلاین مواد پروتئینی و غذایی با ارسال سریع" : null),
            LogoUrl: settings?.Identity?.LogoUrl,
            FaviconUrl: settings?.Identity?.FaviconUrl,
            ContactPhone: settings?.Identity?.ContactPhone ?? (isDemo ? "021-88889999" : null),
            ContactEmail: settings?.Identity?.ContactEmail ?? (isDemo ? "support@shop.local" : null),
            Address: settings?.Identity?.Address ?? (isDemo ? "تهران، خیابان ولیعصر، برج فناوری، طبقه ۴" : null),
            Domain: settings?.Identity?.Domain,
            Currency: currency,
            DisplayCurrencyUnit: displayUnit,
            VatRatePercentage: settings?.Financial?.VatRatePercentage ?? 0m,
            PricesIncludeVat: settings?.Financial?.PricesIncludeVat ?? true,
            HeroTitle: settings?.Homepage?.HeroTitle,
            HeroSubtitle: settings?.Homepage?.HeroSubtitle,
            HeroBannerUrl: settings?.Homepage?.HeroBannerUrl,
            SiteTitle: settings?.Seo?.SiteTitle ?? storeName,
            MetaDescription: settings?.Seo?.MetaDescription ?? settings?.Identity?.Description,
            DefaultKeywords: settings?.Seo?.DefaultKeywords,
            CanonicalDomain: settings?.Seo?.CanonicalDomain ?? settings?.Identity?.Domain,
            IsStorePublished: isPublished,
            TopAnnouncementText: settings?.Identity?.TopAnnouncementText,
            ProductDeliveryText: settings?.Identity?.ProductDeliveryText
        );
    }

    private async Task<List<string>> EvaluateMissingRequirementsAsync(
        StoreBootstrapState bootstrap,
        StoreSettingsDto? settings,
        CancellationToken cancellationToken)
    {
        var missing = new List<string>();

        if (settings?.Identity is null || string.IsNullOrWhiteSpace(settings.Identity.StoreName))
            missing.Add("مشخصات و نام فروشگاه (گام ۱)");

        if (settings?.Financial is null || string.IsNullOrWhiteSpace(settings.Financial.Currency))
            missing.Add("تنظیمات واحد پولی و مالیاتی (گام ۲)");

        var hasCategories = await _context.Categories
            .AnyAsync(c => c.IsActive && c.DataOrigin != DataOrigin.DemoSeed, cancellationToken);
        if (!hasCategories)
            missing.Add("تعریف حداقل یک دسته‌بندی در کاتالوگ (گام ۳)");

        var hasWarehouse = await _context.Warehouses
            .AnyAsync(w => w.IsActive && w.DataOrigin != DataOrigin.DemoSeed, cancellationToken);
        if (!hasWarehouse && (settings?.Inventory is null || string.IsNullOrWhiteSpace(settings.Inventory.DefaultWarehouseName)))
            missing.Add("پیکربندی انبار پیش‌فرض (گام ۴)");

        var hasShipping = await _context.ShippingMethods
            .AnyAsync(s => s.IsActive && s.DataOrigin != DataOrigin.DemoSeed, cancellationToken);
        if (!hasShipping && (settings?.Shipping is null || string.IsNullOrWhiteSpace(settings.Shipping.PrimaryMethodName)))
            missing.Add("پیکربندی حداقل یک روش ارسال فعال (گام ۵)");

        if (!IsValidPaymentConfig(settings?.Payment))
            missing.Add("پیکربندی معتبر درگاه پرداخت الکترونیک (گام ۶)");

        return missing;
    }

    private static bool IsValidPaymentConfig(StorePaymentConfig? payment)
    {
        if (payment is null || !IsValidMerchantId(payment.MerchantId))
            return false;

        if (string.Equals(payment.Provider, "Sadad", StringComparison.OrdinalIgnoreCase) &&
            string.IsNullOrWhiteSpace(payment.TerminalId))
            return false;

        if (string.Equals(payment.Provider, "AsanPardakht", StringComparison.OrdinalIgnoreCase) &&
            string.IsNullOrWhiteSpace(payment.ApiKey))
            return false;

        return true;
    }

    private static bool IsValidMerchantId(string? merchantId)
    {
        if (string.IsNullOrWhiteSpace(merchantId)) return false;
        return !string.Equals(merchantId.Trim(), PlaceholderMerchantId, StringComparison.OrdinalIgnoreCase);
    }

    private async Task SyncTaxRuleAsync(StoreFinancialConfig finConfig, CancellationToken cancellationToken)
    {
        var defaultRule = await _context.TaxRules
            .OrderByDescending(t => t.IsDefault)
            .FirstOrDefaultAsync(t => t.IsDefault || t.Name.Contains("مالیات"), cancellationToken);

        var shouldApplyTaxAtCheckout = !finConfig.PricesIncludeVat && finConfig.VatRatePercentage > 0;

        if (defaultRule is null)
        {
            if (finConfig.VatRatePercentage > 0)
            {
                var otherDefaults = await _context.TaxRules.Where(t => t.IsDefault).ToListAsync(cancellationToken);
                foreach (var r in otherDefaults) r.SetDefault(false);

                var taxRule = TaxRule.Create("مالیات بر ارزش افزوده (VAT)", finConfig.VatRatePercentage, isDefault: true);
                taxRule.SetActive(shouldApplyTaxAtCheckout);
                _context.TaxRules.Add(taxRule);
            }
        }
        else
        {
            defaultRule.Update(defaultRule.Name, finConfig.VatRatePercentage, isDefault: true);
            defaultRule.SetActive(shouldApplyTaxAtCheckout);
        }
    }

    private async Task SyncDefaultWarehouseAsync(StoreInventoryConfig invConfig, string? previousCode, CancellationToken cancellationToken)
    {
        var normalizedCode = invConfig.DefaultWarehouseCode.Trim().ToUpperInvariant();
        var existingWh = await _context.Warehouses.FirstOrDefaultAsync(w => w.Code == normalizedCode, cancellationToken);

        if (existingWh is null && !string.IsNullOrWhiteSpace(previousCode))
        {
            var prevNorm = previousCode.Trim().ToUpperInvariant();
            existingWh = await _context.Warehouses
                .FirstOrDefaultAsync(w => w.Code == prevNorm && w.DataOrigin == DataOrigin.Administrator, cancellationToken);
        }

        var otherDefaults = await _context.Warehouses
            .Where(w => w.IsDefault && (existingWh == null || w.Id != existingWh.Id))
            .ToListAsync(cancellationToken);
        foreach (var other in otherDefaults)
        {
            other.SetDefault(false);
        }

        if (existingWh is not null)
        {
            existingWh.Update(normalizedCode, invConfig.DefaultWarehouseName, existingWh.Address, isDefault: true, isActive: true);
            existingWh.SetProvenance(DataOrigin.Administrator);
        }
        else
        {
            var wh = Warehouse.Create(normalizedCode, invConfig.DefaultWarehouseName, isDefault: true);
            wh.SetProvenance(DataOrigin.Administrator);
            _context.Warehouses.Add(wh);
        }
    }

    private async Task SyncPrimaryShippingMethodAsync(StoreShippingConfig shipConfig, string? previousName, CancellationToken cancellationToken)
    {
        var targetName = shipConfig.PrimaryMethodName.Trim();
        var existingSm = await _context.ShippingMethods
            .FirstOrDefaultAsync(sm => sm.Name == targetName, cancellationToken);

        if (existingSm is null && !string.IsNullOrWhiteSpace(previousName))
        {
            existingSm = await _context.ShippingMethods
                .FirstOrDefaultAsync(sm => sm.Name == previousName.Trim() && sm.DataOrigin == DataOrigin.Administrator, cancellationToken);
        }

        if (existingSm is not null)
        {
            existingSm.Update(
                targetName,
                shipConfig.PrimaryMethodCost,
                existingSm.Description ?? "ارسال سفارشات طبق تعرفه رسمی فروشگاه",
                shipConfig.EstimatedDays,
                shipConfig.FreeShippingThreshold,
                isActive: true);
            existingSm.SetProvenance(DataOrigin.Administrator);
        }
        else
        {
            var sm = ShippingMethod.Create(
                targetName,
                shipConfig.PrimaryMethodCost,
                "ارسال سفارشات طبق تعرفه رسمی فروشگاه",
                shipConfig.EstimatedDays,
                shipConfig.FreeShippingThreshold);
            sm.SetProvenance(DataOrigin.Administrator);
            _context.ShippingMethods.Add(sm);
        }
    }

    private async Task SyncPaymentGatewayAsync(StorePaymentConfig payConfig, CancellationToken cancellationToken)
    {
        var providerType = payConfig.Provider.Trim();
        var gatewayName = providerType.ToLowerInvariant();
        var displayName = !string.IsNullOrWhiteSpace(payConfig.DisplayName)
            ? payConfig.DisplayName.Trim()
            : providerType switch
            {
                "Zibal" => "درگاه پرداخت زیبال",
                "ZarinPal" => "درگاه پرداخت زرین‌پال",
                "Sadad" => "درگاه پرداخت سداد (بانک ملی)",
                "AsanPardakht" => "درگاه پرداخت آسان‌پرداخت",
                "Saman" => "درگاه پرداخت سامان‌کیش",
                "Mellat" => "درگاه به‌پرداخت ملت",
                "Parsian" => "درگاه پرداخت پارسیان",
                "Manual" => "پرداخت در محل / کارت‌به‌کارت",
                _ => $"درگاه {providerType}"
            };

        var gateway = await _context.PaymentGateways
            .FirstOrDefaultAsync(g => g.Name == gatewayName || g.ProviderType == providerType, cancellationToken);

        if (payConfig.IsActive)
        {
            var otherDefaults = await _context.PaymentGateways
                .Where(g => g.IsDefault && (gateway == null || g.Id != gateway.Id))
                .ToListAsync(cancellationToken);
            foreach (var other in otherDefaults)
            {
                other.SetDefault(false);
            }
        }

        if (gateway is not null)
        {
            gateway.Update(
                displayName: displayName,
                providerType: providerType,
                merchantId: payConfig.MerchantId,
                description: gateway.Description,
                apiKey: payConfig.ApiKey ?? gateway.ApiKey,
                terminalId: payConfig.TerminalId ?? gateway.TerminalId,
                username: gateway.Username,
                password: gateway.Password,
                baseUrl: gateway.BaseUrl,
                additionalSettingsJson: gateway.AdditionalSettingsJson,
                isSandbox: payConfig.IsSandbox,
                isActive: payConfig.IsActive,
                isDefault: payConfig.IsActive,
                displayOrder: gateway.DisplayOrder);
        }
        else
        {
            var newGateway = PaymentGateway.Create(
                name: gatewayName,
                displayName: displayName,
                providerType: providerType,
                merchantId: payConfig.MerchantId,
                description: $"پیکربندی‌شده از طریق ویزارد راه‌اندازی ({displayName})",
                apiKey: payConfig.ApiKey,
                terminalId: payConfig.TerminalId,
                isSandbox: payConfig.IsSandbox,
                isActive: payConfig.IsActive,
                isDefault: payConfig.IsActive,
                displayOrder: 1);
            _context.PaymentGateways.Add(newGateway);
        }
    }

    private async Task SyncHomepageCmsAsync(StoreHomepageConfig homeConfig, CancellationToken cancellationToken)
    {
        var bannerUrl = string.IsNullOrWhiteSpace(homeConfig.HeroBannerUrl)
            ? DefaultHeroBannerUrl
            : homeConfig.HeroBannerUrl.Trim();

        var existingHeroBanner = await _context.Banners
            .Where(b => b.Slot == "HomeHero" && b.Language == "fa" && b.DataOrigin == DataOrigin.Administrator)
            .OrderBy(b => b.DisplayOrder)
            .FirstOrDefaultAsync(cancellationToken);

        if (existingHeroBanner is not null)
        {
            existingHeroBanner.Update(
                homeConfig.HeroTitle,
                homeConfig.HeroSubtitle,
                bannerUrl,
                existingHeroBanner.LinkUrl ?? "/products",
                "HomeHero",
                existingHeroBanner.DisplayOrder,
                existingHeroBanner.StartDateUtc,
                existingHeroBanner.EndDateUtc,
                isActive: true,
                language: "fa");
        }
        else
        {
            var banner = Banner.Create(
                homeConfig.HeroTitle,
                homeConfig.HeroSubtitle,
                bannerUrl,
                "/products",
                "HomeHero",
                displayOrder: 1,
                isActive: true,
                language: "fa");
            banner.SetProvenance(DataOrigin.Administrator);
            _context.Banners.Add(banner);
        }

        var heroSection = await _context.HomeSections
            .FirstOrDefaultAsync(s => s.SectionType == "HeroSlider" && s.Language == "fa" && s.DataOrigin == DataOrigin.Administrator, cancellationToken);

        var heroConfigJson = JsonSerializer.Serialize(new
        {
            title = homeConfig.HeroTitle,
            subtitle = homeConfig.HeroSubtitle,
            bannerUrl
        });

        if (heroSection is not null)
        {
            heroSection.Update("HeroSlider", homeConfig.HeroTitle, homeConfig.HeroSubtitle, heroConfigJson, heroSection.DisplayOrder, true, "fa");
        }
        else
        {
            var sec = HomeSection.Create("HeroSlider", homeConfig.HeroTitle, homeConfig.HeroSubtitle, heroConfigJson, 1, true, "fa");
            sec.SetProvenance(DataOrigin.Administrator);
            _context.HomeSections.Add(sec);
        }

        if (homeConfig.FeaturedCategorySlugs is { Count: > 0 })
        {
            var catSection = await _context.HomeSections
                .FirstOrDefaultAsync(s => s.SectionType == "FeaturedCategories" && s.Language == "fa" && s.DataOrigin == DataOrigin.Administrator, cancellationToken);
            var catConfigJson = JsonSerializer.Serialize(new { slugs = homeConfig.FeaturedCategorySlugs });

            if (catSection is not null)
            {
                catSection.Update("FeaturedCategories", "دسته‌بندی‌های برگزیده", null, catConfigJson, catSection.DisplayOrder, true, "fa");
            }
            else
            {
                var sec = HomeSection.Create("FeaturedCategories", "دسته‌بندی‌های برگزیده", null, catConfigJson, 2, true, "fa");
                sec.SetProvenance(DataOrigin.Administrator);
                _context.HomeSections.Add(sec);
            }
        }
    }

    private async Task SyncSeoMetadataAsync(StoreSeoConfig seoConfig, CancellationToken cancellationToken)
    {
        var globalTemplate = await _context.SeoTemplates
            .FirstOrDefaultAsync(t => t.EntityType == "Global" && t.Language == "fa", cancellationToken);

        var titlePattern = $"{{Title}} | {seoConfig.SiteTitle.Trim()}";
        var descPattern = !string.IsNullOrWhiteSpace(seoConfig.MetaDescription)
            ? seoConfig.MetaDescription.Trim()
            : "{Description}";

        if (globalTemplate is not null)
        {
            globalTemplate.Update("Global", titlePattern, descPattern, seoConfig.DefaultKeywords, globalTemplate.OgImagePattern, "fa", true);
        }
        else
        {
            _context.SeoTemplates.Add(SeoTemplate.Create("Global", titlePattern, descPattern, seoConfig.DefaultKeywords, null, "fa", true));
        }

        var rootMeta = await _context.SeoMetadata
            .FirstOrDefaultAsync(m => m.RoutePattern == "/" && m.Language == "fa", cancellationToken);

        var metaDescription = !string.IsNullOrWhiteSpace(seoConfig.MetaDescription)
            ? seoConfig.MetaDescription.Trim()
            : seoConfig.SiteTitle.Trim();

        if (rootMeta is not null)
        {
            rootMeta.Update(
                "/",
                seoConfig.SiteTitle.Trim(),
                metaDescription,
                seoConfig.DefaultKeywords,
                seoConfig.SiteTitle.Trim(),
                metaDescription,
                rootMeta.OgImage,
                seoConfig.CanonicalDomain,
                "index, follow",
                "fa",
                true);
        }
        else
        {
            _context.SeoMetadata.Add(SeoMetadata.Create(
                "/",
                seoConfig.SiteTitle.Trim(),
                metaDescription,
                seoConfig.DefaultKeywords,
                seoConfig.SiteTitle.Trim(),
                metaDescription,
                null,
                seoConfig.CanonicalDomain,
                "index, follow",
                "fa",
                true));
        }
    }

    private static StoreSettingsDto? DeserializeSettings(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        try
        {
            return JsonSerializer.Deserialize<StoreSettingsDto>(json, JsonOptions);
        }
        catch
        {
            return null;
        }
    }

    private static List<string> ParseCsvLine(string line)
    {
        var fields = new List<string>();
        var current = new StringBuilder();
        bool inQuotes = false;

        for (int i = 0; i < line.Length; i++)
        {
            char c = line[i];
            if (c == '"')
            {
                if (inQuotes && i + 1 < line.Length && line[i + 1] == '"')
                {
                    current.Append('"');
                    i++;
                }
                else
                {
                    inQuotes = !inQuotes;
                }
            }
            else if (c == ',' && !inQuotes)
            {
                fields.Add(current.ToString());
                current.Clear();
            }
            else
            {
                current.Append(c);
            }
        }
        fields.Add(current.ToString());
        return fields;
    }

    private static string NormalizeSlug(string rawSlug, string fallbackName)
    {
        var source = string.IsNullOrWhiteSpace(rawSlug) ? fallbackName : rawSlug;
        var clean = Regex.Replace(source.Trim().ToLowerInvariant(), @"[\s_]+", "-");
        clean = Regex.Replace(clean, @"[^a-z0-9\u0600-\u06FF\-]", "");
        clean = clean.Trim('-');
        if (string.IsNullOrWhiteSpace(clean))
        {
            clean = "item-" + ComputeShortHash(source);
        }
        return clean.Length > 200 ? clean[..200] : clean;
    }

    private static string GenerateUniqueCategorySlug(string categoryName, HashSet<string> usedSlugs)
    {
        var asciiOnly = Regex.Replace(categoryName.Trim().ToLowerInvariant(), @"[^a-z0-9]+", "-").Trim('-');
        var baseSlug = !string.IsNullOrWhiteSpace(asciiOnly)
            ? asciiOnly
            : $"cat-{ComputeShortHash(categoryName)}";

        var candidate = baseSlug;
        int suffix = 2;
        while (usedSlugs.Contains(candidate))
        {
            candidate = $"{baseSlug}-{suffix++}";
        }
        return candidate;
    }

    private static string ComputeShortHash(string input)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(input.Trim().ToLowerInvariant()));
        return Convert.ToHexString(bytes)[..8].ToLowerInvariant();
    }

    private static List<CategoryTemplateItem> GetStarterCategoryTemplates(string group)
    {
        return group.ToLowerInvariant() switch
        {
            "digital" => new List<CategoryTemplateItem>
            {
                new("کالای دیجیتال", "digital", "انواع لوازم الکترونیکی و دیجیتال", new List<CategoryTemplateItem>
                {
                    new("موبایل و تبلت", "mobile-tablet", "گوشی‌های هوشمند و تبلت‌ها"),
                    new("لپ‌تاپ و کامپیوتر", "laptop-pc", "رایانه‌های همراه و تجهیزات جانبی"),
                    new("لوازم جانبی دیجیتال", "digital-accessories", "کابل، پاوربانک، هدفون و قاب")
                })
            },
            "fashion" => new List<CategoryTemplateItem>
            {
                new("مد و پوشاک", "fashion", "انواع لباس، کیف و کفش", new List<CategoryTemplateItem>
                {
                    new("پوشاک مردانه", "mens-clothing", "پیراهن، شلوار و کت مردانه"),
                    new("پوشاک زنانه", "womens-clothing", "مانتو، شومیز و لباس زنانه"),
                    new("کیف و کفش", "shoes-bags", "انواع کیف چرمی و کفش مجلسی و اسپرت")
                })
            },
            "general" => new List<CategoryTemplateItem>
            {
                new("محصولات ویژه", "featured-items", "کالاهای منتخب و پرفروش فروشگاه"),
                new("کالاهای مصرفی", "consumables", "مایحتاج عمومی و روزانه"),
                new("لوازم و تجهیزات", "equipment", "تجهیزات و اقلام کاربردی")
            },
            _ => new List<CategoryTemplateItem>
            {
                new("سوپرمارکت و مواد غذایی", "grocery", "مایحتاج روزانه، خواربار و نوشیدنی", new List<CategoryTemplateItem>
                {
                    new("لبنیات و پروتئین", "dairy-protein", "شیر، ماست، پنیر، تخم‌مرغ و گوشت"),
                    new("میوه و سبزیجات", "fruits-veggies", "میوه‌ها و صیفی‌جات تازه دستچین"),
                    new("خواربار و خشکبار", "pantry-nuts", "برنج، روغن، حبوبات و ماکارونی"),
                    new("شوینده و بهداشتی", "cleaning-hygiene", "مواد شوینده ظروف و لباس، بهداشت فردی")
                })
            }
        };
    }
}

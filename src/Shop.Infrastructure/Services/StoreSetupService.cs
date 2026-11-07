using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Shop.Application.Modules.Bootstrap;
using Shop.Domain.Common;
using Shop.Domain.Modules.Bootstrap;
using Shop.Domain.Modules.Catalog;
using Shop.Domain.Modules.Inventory;
using Shop.Domain.Modules.Shipping;
using Shop.Infrastructure.Persistence;

namespace Shop.Infrastructure.Services;

public class StoreSetupService : IStoreSetupService
{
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
        var settings = !string.IsNullOrWhiteSpace(bootstrap.StoreSettingsJson)
            ? JsonSerializer.Deserialize<StoreSettingsDto>(bootstrap.StoreSettingsJson, JsonOptions)
            : null;

        var missing = new List<string>();
        if (settings?.Identity is null || string.IsNullOrWhiteSpace(settings.Identity.StoreName))
            missing.Add("مشخصات و نام فروشگاه (گام ۱)");
        if (settings?.Financial is null || string.IsNullOrWhiteSpace(settings.Financial.Currency))
            missing.Add("تنظیمات واحد پولی و مالیاتی (گام ۲)");

        var hasCategories = await _context.Categories.AnyAsync(cancellationToken);
        if (!hasCategories)
            missing.Add("تعریف حداقل یک دسته‌بندی در کاتالوگ (گام ۳)");

        var hasShipping = await _context.ShippingMethods.AnyAsync(s => s.IsActive, cancellationToken);
        if (!hasShipping && (settings?.Shipping is null || string.IsNullOrWhiteSpace(settings.Shipping.PrimaryMethodName)))
            missing.Add("پیکربندی حداقل یک روش ارسال فعال (گام ۵)");

        if (settings?.Payment is null || string.IsNullOrWhiteSpace(settings.Payment.MerchantId))
            missing.Add("پیکربندی درگاه پرداخت الکترونیک (گام ۶)");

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
        var currentSettings = (!string.IsNullOrWhiteSpace(bootstrap.StoreSettingsJson)
            ? JsonSerializer.Deserialize<StoreSettingsDto>(bootstrap.StoreSettingsJson, JsonOptions)
            : null) ?? new StoreSettingsDto(null, null, null, null, null, null, null);

        switch (stepNumber)
        {
            case 1:
                var idConfig = JsonSerializer.Deserialize<StoreIdentityConfig>(stepData.GetRawText(), JsonOptions);
                if (string.IsNullOrWhiteSpace(idConfig?.StoreName))
                    throw new ArgumentException("نام فروشگاه الزامی است.");
                currentSettings = currentSettings with { Identity = idConfig };
                break;

            case 2:
                var finConfig = JsonSerializer.Deserialize<StoreFinancialConfig>(stepData.GetRawText(), JsonOptions);
                if (string.IsNullOrWhiteSpace(finConfig?.Currency))
                    throw new ArgumentException("واحد پولی (تومان یا ریال) الزامی است.");
                currentSettings = currentSettings with { Financial = finConfig };
                break;

            case 3:
                // Catalog metadata step
                break;

            case 4:
                var invConfig = JsonSerializer.Deserialize<StoreInventoryConfig>(stepData.GetRawText(), JsonOptions);
                if (invConfig != null && !string.IsNullOrWhiteSpace(invConfig.DefaultWarehouseName))
                {
                    var existingWh = await _context.Warehouses.FirstOrDefaultAsync(w => w.Code == invConfig.DefaultWarehouseCode, cancellationToken);
                    if (existingWh is null)
                    {
                        var wh = Warehouse.Create(invConfig.DefaultWarehouseCode, invConfig.DefaultWarehouseName, isDefault: true);
                        wh.SetProvenance(DataOrigin.Administrator);
                        _context.Warehouses.Add(wh);
                    }
                }
                currentSettings = currentSettings with { Inventory = invConfig };
                break;

            case 5:
                var shipConfig = JsonSerializer.Deserialize<StoreShippingConfig>(stepData.GetRawText(), JsonOptions);
                if (shipConfig != null && !string.IsNullOrWhiteSpace(shipConfig.PrimaryMethodName))
                {
                    var existingSm = await _context.ShippingMethods.FirstOrDefaultAsync(sm => sm.Name == shipConfig.PrimaryMethodName, cancellationToken);
                    if (existingSm is null)
                    {
                        var sm = ShippingMethod.Create(
                            shipConfig.PrimaryMethodName,
                            shipConfig.PrimaryMethodCost,
                            "ارسال سفارشات طبق تعرفه رسمی فروشگاه",
                            shipConfig.EstimatedDays,
                            shipConfig.FreeShippingThreshold);
                        sm.SetProvenance(DataOrigin.Administrator);
                        _context.ShippingMethods.Add(sm);
                    }
                }
                currentSettings = currentSettings with { Shipping = shipConfig };
                break;

            case 6:
                var payConfig = JsonSerializer.Deserialize<StorePaymentConfig>(stepData.GetRawText(), JsonOptions);
                currentSettings = currentSettings with { Payment = payConfig };
                break;

            case 7:
                var homeConfig = JsonSerializer.Deserialize<StoreHomepageConfig>(stepData.GetRawText(), JsonOptions);
                currentSettings = currentSettings with { Homepage = homeConfig };
                break;

            case 8:
                var seoConfig = JsonSerializer.Deserialize<StoreSeoConfig>(stepData.GetRawText(), JsonOptions);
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

        var nextStep = Math.Min(8, stepNumber + 1);
        var newStatus = completedSteps.Count >= 7 ? StoreSetupStatus.ReadyForReview : StoreSetupStatus.InProgress;

        var updatedSettingsJson = JsonSerializer.Serialize(currentSettings);
        var updatedStepsJson = JsonSerializer.Serialize(completedSteps);

        bootstrap.UpdateSetupProgress(nextStep, updatedStepsJson, updatedSettingsJson, newStatus);
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Saved store setup step {Step} by administrator {AdminId}.", stepNumber, adminUserId);

        return await GetSetupStatusAsync(cancellationToken);
    }

    public async Task<int> CreateStarterCategoriesAsync(string templateGroup, string adminUserId, CancellationToken cancellationToken = default)
    {
        var templates = GetStarterCategoryTemplates(templateGroup);
        int createdCount = 0;

        foreach (var t in templates)
        {
            if (!await _context.Categories.AnyAsync(c => c.Slug == t.Slug, cancellationToken))
            {
                var parent = Category.Create(t.Name, t.Slug, t.Description, null, null, createdCount + 1);
                parent.SetProvenance(DataOrigin.Administrator);
                _context.Categories.Add(parent);
                createdCount++;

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
        }

        await _context.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Created {Count} starter categories for group '{Group}'.", createdCount, templateGroup);
        return createdCount;
    }

    public async Task<int> ImportCatalogCsvAsync(Stream fileStream, string adminUserId, CancellationToken cancellationToken = default)
    {
        using var reader = new StreamReader(fileStream);
        string? header = await reader.ReadLineAsync(cancellationToken);
        if (header is null) return 0;

        int imported = 0;
        string? line;
        while ((line = await reader.ReadLineAsync(cancellationToken)) != null)
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            var parts = line.Split(',');
            if (parts.Length < 3) continue;

            var name = parts[0].Trim();
            var slug = parts[1].Trim().ToLowerInvariant();
            if (!decimal.TryParse(parts[2].Trim(), out var price)) continue;
            var sku = parts.Length > 3 ? parts[3].Trim() : $"SKU-{slug.ToUpperInvariant()}";
            var categoryName = parts.Length > 4 ? parts[4].Trim() : "عمومی";

            // Find or create category
            var catSlug = slug + "-cat";
            var cat = await _context.Categories.FirstOrDefaultAsync(c => c.Name == categoryName, cancellationToken);
            if (cat is null)
            {
                cat = Category.Create(categoryName, catSlug, $"دسته‌بندی {categoryName}");
                cat.SetProvenance(DataOrigin.Administrator);
                _context.Categories.Add(cat);
                await _context.SaveChangesAsync(cancellationToken);
            }

            if (!await _context.Products.AnyAsync(p => p.Slug == slug, cancellationToken))
            {
                var prod = Product.Create(name, slug, price, $"توضیح کوتاه {name}", $"توضیحات کامل برای {name}");
                prod.SetProvenance(DataOrigin.Administrator);
                prod.AddCategory(cat.Id, isPrimary: true);
                prod.AddVariant(sku, price);
                prod.Publish();

                foreach (var v in prod.Variants)
                {
                    v.SetProvenance(DataOrigin.Administrator);
                }

                _context.Products.Add(prod);
                imported++;
            }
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

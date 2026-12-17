using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shop.Api.Common;
using Shop.Api.Controllers.Admin;
using Shop.Application.Modules.Bootstrap;
using Shop.Application.Modules.Identity;
using Shop.Domain.Common;
using Shop.Domain.Modules.Bootstrap;
using Shop.Domain.Modules.Catalog;
using Shop.Domain.Modules.Orders;
using Shop.Infrastructure.Persistence;
using Xunit;

namespace Shop.IntegrationTests.Controllers;

public class DemoDataPurgeAndSetupIntegrationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public DemoDataPurgeAndSetupIntegrationTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    private async Task<string> GetAdminTokenAsync()
    {
        var loginResponse = await _client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequestDto("admin@shop.local", "Admin@123456"));
        var loginResult = await loginResponse.Content.ReadFromJsonAsync<ApiResponse<AuthResponseDto>>();
        return loginResult!.Data!.AccessToken;
    }

    [Fact]
    public async Task Scenario1_FreshDatabase_ShouldHaveDemoSeeded_AndBootstrapState()
    {
        // Assert: Database seeded automatically during factory startup
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ShopDbContext>();

        var bootstrap = await context.StoreBootstrapStates.FirstOrDefaultAsync();
        bootstrap.Should().NotBeNull();
        bootstrap!.Status.Should().Be(BootstrapStatus.DemoSeeded);

        var demoCategories = await context.Categories.Where(c => c.DataOrigin == DataOrigin.DemoSeed).ToListAsync();
        demoCategories.Should().NotBeEmpty();

        var demoProducts = await context.Products.Where(p => p.DataOrigin == DataOrigin.DemoSeed).ToListAsync();
        demoProducts.Should().NotBeEmpty();
    }

    [Fact]
    public async Task Scenario2_RepeatedStartup_ShouldNotDuplicateDemoRecords()
    {
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ShopDbContext>();

        var initialCatCount = await context.Categories.CountAsync();
        var initialProdCount = await context.Products.CountAsync();

        // Run seeder again
        await GroceryDemoDataSeeder.SeedAsync(scope.ServiceProvider);

        var afterCatCount = await context.Categories.CountAsync();
        var afterProdCount = await context.Products.CountAsync();

        afterCatCount.Should().Be(initialCatCount);
        afterProdCount.Should().Be(initialProdCount);
    }

    [Fact]
    public async Task Scenario3_GetDemoStatusAndPreview_ShouldReturnAccurateCounts()
    {
        var token = await GetAdminTokenAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Ensure demo data is present
        using (var scope = _factory.Services.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<ShopDbContext>();
            if (!await context.Categories.AnyAsync(c => c.DataOrigin == DataOrigin.DemoSeed))
            {
                await GroceryDemoDataSeeder.SeedAsync(scope.ServiceProvider, forceSeed: true);
            }
        }

        // Status
        var statusRes = await _client.GetAsync("/api/v1/admin/demo-data/status");
        statusRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var statusData = await statusRes.Content.ReadFromJsonAsync<ApiResponse<DemoDataStatusDto>>();
        statusData.Should().NotBeNull();
        statusData!.Data!.DemoCategoriesCount.Should().BeGreaterThan(0);
        statusData.Data.DemoProductsCount.Should().BeGreaterThan(0);

        // Preview
        var previewRes = await _client.GetAsync("/api/v1/admin/demo-data/preview");
        previewRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var previewData = await previewRes.Content.ReadFromJsonAsync<ApiResponse<DemoDataPreviewDto>>();
        previewData.Should().NotBeNull();
        previewData!.Data!.CategoriesToDelete.Should().Be(statusData.Data.DemoCategoriesCount);
        (previewData.Data.ProductsToDelete + previewData.Data.ProductsToArchive).Should().Be(statusData.Data.DemoProductsCount);
        (previewData.Data.VariantsToDelete + previewData.Data.VariantsToArchive).Should().Be(statusData.Data.DemoVariantsCount);
    }

    [Fact]
    public async Task Scenario4_PurgeWithoutCorrectConfirmationText_ShouldFail()
    {
        var token = await GetAdminTokenAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var badRequest = new PurgeConfirmationRequest("WrongText");
        var res = await _client.PostAsJsonAsync("/api/v1/admin/demo-data/purge", badRequest);

        res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Scenario5_PurgeWithOrdersReferencingDemoVariants_ShouldArchiveVariantsAndPreserveOrder()
    {
        var token = await GetAdminTokenAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using (var scope = _factory.Services.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<ShopDbContext>();
            var demoProduct = await context.Products.Include(p => p.Variants).FirstOrDefaultAsync(p => p.DataOrigin == DataOrigin.DemoSeed);
            demoProduct.Should().NotBeNull();

            var variant = demoProduct!.Variants.First();

            // Create a real order referencing this variant
            var address = new OrderAddressSnapshot("خریدار نمونه", "۰۹۱۲۳۴۵۶۷۸۹", "تهران", "تهران", "خیابان آزادی", "1234567890");
            var order = Order.Create(
                orderNumber: "ORD-DEMO-TEST-01",
                customerEmail: "test@customer.com",
                shippingAddress: address,
                shippingMethodName: "پیک اکسپرس",
                shippingFee: 25000,
                subtotal: variant.Price,
                discountAmount: 0,
                taxAmount: 0,
                totalAmount: variant.Price + 25000,
                currency: "TOMAN"
            );
            order.AddItem(variant.Id, demoProduct.Id, demoProduct.Name, variant.Sku, variant.Price, 0, 1);
            order.MarkAsPaid();

            context.Orders.Add(order);
            await context.SaveChangesAsync();
        }

        // Preview should now warn that a product will be archived instead of deleted
        var previewRes = await _client.GetAsync("/api/v1/admin/demo-data/preview");
        var previewData = await previewRes.Content.ReadFromJsonAsync<ApiResponse<DemoDataPreviewDto>>();
        previewData!.Data!.ProductsToArchive.Should().BeGreaterThan(0);
        previewData.Data.VariantsToArchive.Should().BeGreaterThan(0);
        previewData.Data.HasOrdersReferencingDemoData.Should().BeTrue();

        // Perform safe purge
        var purgeRes = await _client.PostAsJsonAsync("/api/v1/admin/demo-data/purge", new PurgeConfirmationRequest("حذف اطلاعات نمونه"));
        purgeRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var purgeData = await purgeRes.Content.ReadFromJsonAsync<ApiResponse<DemoPurgeResultDto>>();
        purgeData!.Data!.ProductsArchived.Should().BeGreaterThan(0);

        // Verify order is intact and variant is archived
        using (var verifyScope = _factory.Services.CreateScope())
        {
            var context = verifyScope.ServiceProvider.GetRequiredService<ShopDbContext>();

            var savedOrder = await context.Orders.Include(o => o.Items).FirstOrDefaultAsync(o => o.OrderNumber == "ORD-DEMO-TEST-01");
            savedOrder.Should().NotBeNull();
            savedOrder!.Items.Should().HaveCount(1);

            // Admin account is preserved
            var adminUser = await context.Users.FirstOrDefaultAsync(u => u.Email == "admin@shop.local");
            adminUser.Should().NotBeNull();

            // Bootstrap status transitioned to DemoPurged
            var bootstrap = await context.StoreBootstrapStates.OrderByDescending(b => b.CreatedAtUtc).FirstOrDefaultAsync();
            bootstrap!.Status.Should().Be(BootstrapStatus.DemoPurged);
        }
    }

    [Fact]
    public async Task Scenario6_RestartAfterPurge_MustNotRecreateDemoData()
    {
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ShopDbContext>();

        var catCountBefore = await context.Categories.CountAsync();

        // Try seeding again
        await GroceryDemoDataSeeder.SeedAsync(scope.ServiceProvider);

        var catCountAfter = await context.Categories.CountAsync();
        catCountAfter.Should().Be(catCountBefore);
    }

    [Fact]
    public async Task Scenario7_StoreSetupWizard_SaveStepsAndPublish()
    {
        var token = await GetAdminTokenAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Step 1: Save identity
        var step1Res = await _client.PostAsJsonAsync("/api/v1/admin/store-setup/step/1", new
        {
            storeName = "فروشگاه ارگانیک سلامت",
            domain = "https://organic.shop.local",
            description = "عرضه مستقیم محصولات طبیعی و ارگانیک",
            contactPhone = "02177777777",
            contactEmail = "info@organic.shop.local",
            address = "تهران، میدان ونک"
        });
        step1Res.StatusCode.Should().Be(HttpStatusCode.OK);

        // Step 2: Save financial with Toman explicitly distinguished
        var step2Res = await _client.PostAsJsonAsync("/api/v1/admin/store-setup/step/2", new
        {
            currency = "TOMAN",
            displayCurrencyUnit = "تومان",
            internalCurrencyUnit = "TOMAN",
            currencyPrecision = 0,
            vatRatePercentage = 10,
            pricesIncludeVat = true
        });
        step2Res.StatusCode.Should().Be(HttpStatusCode.OK);

        // Step 3: Create starter categories without fake products
        var starterRes = await _client.PostAsJsonAsync("/api/v1/admin/store-setup/starter-categories", new
        {
            templateGroup = "grocery"
        });
        starterRes.StatusCode.Should().Be(HttpStatusCode.OK);

        // Step 4: Inventory
        var step4Res = await _client.PostAsJsonAsync("/api/v1/admin/store-setup/step/4", new
        {
            defaultWarehouseName = "انبار مرکزی ارگانیک",
            defaultWarehouseCode = "WH-ORG-01",
            defaultLowStockThreshold = 10,
            notifyOnLowStock = true
        });
        step4Res.StatusCode.Should().Be(HttpStatusCode.OK);

        // Step 5: Shipping
        var step5Res = await _client.PostAsJsonAsync("/api/v1/admin/store-setup/step/5", new
        {
            primaryMethodName = "ارسال با ناوگان ویژه سلامت",
            primaryMethodCost = 40000,
            freeShippingThreshold = 600000,
            estimatedDays = 1
        });
        step5Res.StatusCode.Should().Be(HttpStatusCode.OK);

        // Step 6: Payment
        var step6Res = await _client.PostAsJsonAsync("/api/v1/admin/store-setup/step/6", new
        {
            provider = "ZarinPal",
            merchantId = "11111111-2222-3333-4444-555555555555",
            isSandbox = true,
            isActive = true
        });
        step6Res.StatusCode.Should().Be(HttpStatusCode.OK);

        // Step 7: Homepage
        var step7Res = await _client.PostAsJsonAsync("/api/v1/admin/store-setup/step/7", new
        {
            heroTitle = "فروشگاه ارگانیک سلامت",
            heroSubtitle = "سلامتی شما با محصولات صددرصد طبیعی",
            heroBannerUrl = "/uploads/banners/organic-hero.svg"
        });
        step7Res.StatusCode.Should().Be(HttpStatusCode.OK);

        // Step 8: SEO
        var step8Res = await _client.PostAsJsonAsync("/api/v1/admin/store-setup/step/8", new
        {
            siteTitle = "فروشگاه ارگانیک سلامت | خرید مستقیم محصولات طبیعی",
            metaDescription = "بهترین محصولات ارگانیک با نشان استاندارد و تحویل روز",
            canonicalDomain = "https://organic.shop.local"
        });
        step8Res.StatusCode.Should().Be(HttpStatusCode.OK);

        // Check setup status
        var statusRes = await _client.GetAsync("/api/v1/admin/store-setup/status");
        statusRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var statusData = await statusRes.Content.ReadFromJsonAsync<ApiResponse<StoreSetupStatusDto>>();
        statusData!.Data!.IsReadyForPublication.Should().BeTrue();

        // Publish store
        var publishRes = await _client.PostAsync("/api/v1/admin/store-setup/publish", null);
        publishRes.StatusCode.Should().Be(HttpStatusCode.OK);

        // Verify state is CustomStore & Published
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ShopDbContext>();
        var bootstrap = await context.StoreBootstrapStates.OrderByDescending(b => b.CreatedAtUtc).FirstOrDefaultAsync();
        bootstrap!.Status.Should().Be(BootstrapStatus.CustomStore);
        bootstrap.SetupStatus.Should().Be(StoreSetupStatus.Published);

        // Verify synced entities exist in real modules
        var warehouse = await context.Warehouses.FirstOrDefaultAsync(w => w.Code == "WH-ORG-01");
        warehouse.Should().NotBeNull();
        warehouse!.IsDefault.Should().BeTrue();
        warehouse.Name.Should().Be("انبار مرکزی ارگانیک");

        var gateway = await context.PaymentGateways.FirstOrDefaultAsync(g => g.ProviderType == "ZarinPal");
        gateway.Should().NotBeNull();
        gateway!.MerchantId.Should().Be("11111111-2222-3333-4444-555555555555");

        var heroBanner = await context.Banners.FirstOrDefaultAsync(b => b.Slot == "HomeHero" && b.Title == "فروشگاه ارگانیک سلامت");
        heroBanner.Should().NotBeNull();

        var rootSeo = await context.SeoMetadata.FirstOrDefaultAsync(m => m.RoutePattern == "/" && m.Language == "fa");
        rootSeo.Should().NotBeNull();
        rootSeo!.Title.Should().Be("فروشگاه ارگانیک سلامت | خرید مستقیم محصولات طبیعی");

        // Verify public storefront settings endpoint reflects saved setup
        var publicRes = await _client.GetAsync("/api/v1/storefront/settings");
        publicRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var publicData = await publicRes.Content.ReadFromJsonAsync<ApiResponse<PublicStoreSettingsDto>>();
        publicData!.Data!.StoreName.Should().Be("فروشگاه ارگانیک سلامت");
        publicData.Data.Currency.Should().Be("TOMAN");
        publicData.Data.DisplayCurrencyUnit.Should().Be("تومان");
        publicData.Data.IsStorePublished.Should().BeTrue();
    }

    [Fact]
    public async Task Scenario8_StoreSetup_RejectsPlaceholderMerchant_AndImportsCsvWithStock()
    {
        var token = await GetAdminTokenAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Reject placeholder merchantId
        var badPayRes = await _client.PostAsJsonAsync("/api/v1/admin/store-setup/step/6", new
        {
            provider = "ZarinPal",
            merchantId = "00000000-0000-0000-0000-000000000000",
            isSandbox = true,
            isActive = true
        });
        badPayRes.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        // Ensure default warehouse exists before CSV import
        await _client.PostAsJsonAsync("/api/v1/admin/store-setup/step/4", new
        {
            defaultWarehouseName = "انبار مرکزی تست",
            defaultWarehouseCode = "WH-CSV-01",
            defaultLowStockThreshold = 5,
            notifyOnLowStock = true
        });

        // Import CSV with quoted commas, duplicate SKU, and initial stock
        var csv = "name,slug,price,sku,category,stock\n" +
                  "\"عسل طبیعی، کوهستان\",raw-mountain-honey,450000,SKU-HONEY-01,عسل و فرآورده‌ها,25\n" +
                  "\"شیره انگور، سنتی\",grape-syrup,180000,SKU-HONEY-01,عسل و فرآورده‌ها,10\n" +
                  "\"روغن زیتون بکر\",virgin-olive-oil,320000,SKU-OLIVE-01,روغن‌های طبیعی,15\n";

        using var content = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent(System.Text.Encoding.UTF8.GetBytes(csv));
        fileContent.Headers.ContentType = MediaTypeHeaderValue.Parse("text/csv");
        content.Add(fileContent, "file", "catalog.csv");

        var importRes = await _client.PostAsync("/api/v1/admin/store-setup/import-catalog", content);
        importRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var importData = await importRes.Content.ReadFromJsonAsync<ApiResponse<int>>();
        importData!.Data.Should().Be(2); // 3rd row skipped due to duplicate SKU

        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ShopDbContext>();
        var honey = await context.Products.Include(p => p.Variants).FirstOrDefaultAsync(p => p.Slug == "raw-mountain-honey");
        honey.Should().NotBeNull();
        honey!.Name.Should().Be("عسل طبیعی، کوهستان");

        var honeyVariantId = honey.Variants.First().Id;
        var stockItem = await context.StockItems.FirstOrDefaultAsync(si => si.ProductVariantId == honeyVariantId);
        stockItem.Should().NotBeNull();
        stockItem!.QuantityOnHand.Should().Be(25);
    }
}

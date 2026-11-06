using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shop.Api.Common;
using Shop.Application.Common;
using Shop.Application.Modules.Catalog;
using Shop.Domain.Modules.Catalog;
using Shop.Infrastructure.Persistence;

namespace Shop.IntegrationTests.Controllers;

public class GroceryDemoBootstrapIntegrationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;
    private readonly CustomWebApplicationFactory _factory;

    public GroceryDemoBootstrapIntegrationTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Bootstrap_ShouldSeedCategories_WithAtLeast12Categories()
    {
        // Act
        var response = await _client.GetAsync("/api/v1/storefront/catalog/categories");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<ApiResponse<List<CategoryDto>>>();
        result.Should().NotBeNull();
        result!.IsSuccess.Should().BeTrue();
        result.Data.Should().NotBeNull();
        result.Data!.Count.Should().BeGreaterOrEqualTo(12);

        var slugs = result.Data.Select(c => c.Slug).ToList();
        slugs.Should().Contain(new[]
        {
            "fresh-fruits",
            "fresh-vegetables",
            "dairy-and-eggs",
            "meat-and-poultry",
            "rice-and-grains",
            "detergents-and-hygiene"
        });
    }

    [Fact]
    public async Task Bootstrap_ShouldSeedApproximately100GroceryProducts()
    {
        // Act
        var response = await _client.GetAsync("/api/v1/storefront/catalog/products?pageSize=120");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<ApiResponse<PagedList<ProductSummaryDto>>>();
        result.Should().NotBeNull();
        result!.IsSuccess.Should().BeTrue();
        result.Data.Should().NotBeNull();
        result.Data!.TotalCount.Should().BeGreaterOrEqualTo(100);
        result.Data.Items.Should().NotBeEmpty();
    }

    [Fact]
    public async Task Bootstrap_AllPublishedProducts_MustHaveValidLocalImageAndCategory()
    {
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ShopDbContext>();

        var products = await context.Products
            .Include(p => p.Images)
            .Include(p => p.ProductCategories)
            .Include(p => p.Variants)
            .Where(p => p.Status == ProductStatus.Published)
            .ToListAsync();

        products.Should().NotBeEmpty();
        products.Count.Should().BeGreaterOrEqualTo(100);

        foreach (var p in products)
        {
            // Category check
            p.ProductCategories.Should().NotBeEmpty($"Product '{p.Name}' must belong to at least one category");

            // Variant & Pricing check
            p.Variants.Should().NotBeEmpty($"Product '{p.Name}' must have a purchasable variant");
            var primaryVariant = p.Variants.First();
            primaryVariant.Price.Should().BeGreaterThan(0, $"Product '{p.Name}' price must be positive");
            primaryVariant.Sku.Should().NotBeNullOrWhiteSpace();

            // Image check
            p.Images.Should().NotBeEmpty($"Product '{p.Name}' must have a product image");
            var mainImage = p.Images.FirstOrDefault(i => i.IsMain) ?? p.Images.First();
            mainImage.Url.Should().StartWith("/uploads/products/");
            mainImage.AltText.Should().NotBeNullOrWhiteSpace();
        }
    }

    [Fact]
    public async Task Bootstrap_InitialInventory_ShouldBePositiveForSeededProducts()
    {
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ShopDbContext>();

        var stockItems = await context.StockItems.ToListAsync();
        stockItems.Should().NotBeEmpty();
        stockItems.Count.Should().BeGreaterOrEqualTo(100);

        foreach (var item in stockItems)
        {
            item.QuantityOnHand.Should().BeGreaterThan(0, "All demo products must have positive stock on hand");
            item.QuantityAvailable.Should().BeGreaterThan(0);
        }
    }

    [Fact]
    public async Task Bootstrap_RepeatedSeeding_ShouldBeIdempotentAndNotDuplicateData()
    {
        using (var scope = _factory.Services.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<ShopDbContext>();
            var initialProductCount = await context.Products.CountAsync();
            var initialCatCount = await context.Categories.CountAsync();

            // Run seeder again
            await GroceryDemoDataSeeder.SeedAsync(scope.ServiceProvider);

            var postProductCount = await context.Products.CountAsync();
            var postCatCount = await context.Categories.CountAsync();

            postProductCount.Should().Be(initialProductCount, "Re-running seeder must not create duplicate products");
            postCatCount.Should().Be(initialCatCount, "Re-running seeder must not create duplicate categories");
        }
    }

    [Fact]
    public async Task Bootstrap_DemoShippingAndCoupon_ShouldBeAvailable()
    {
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ShopDbContext>();

        var shippingMethods = await context.ShippingMethods.ToListAsync();
        shippingMethods.Should().Contain(sm => sm.Name.Contains("پیک اکسپرس تازهچین"));

        var coupon = await context.Coupons.FirstOrDefaultAsync(c => c.Code == "TAZEH20");
        coupon.Should().NotBeNull();
        coupon!.DiscountValue.Should().Be(20);
        coupon.IsActive.Should().BeTrue();
    }
}

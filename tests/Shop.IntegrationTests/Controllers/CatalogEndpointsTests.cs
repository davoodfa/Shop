using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using Shop.Api.Common;
using Shop.Application.Common;
using Shop.Application.Modules.Catalog;
using Shop.Application.Modules.Identity;
using Xunit;

namespace Shop.IntegrationTests.Controllers;

public class CatalogEndpointsTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public CatalogEndpointsTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    private async Task<string> GetAdminTokenAsync()
    {
        var loginResponse = await _client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequestDto("admin@shop.local", "Admin@123456"));
        var loginResult = await loginResponse.Content.ReadFromJsonAsync<ApiResponse<AuthResponseDto>>();
        return loginResult!.Data!.AccessToken;
    }

    [Fact]
    public async Task Category_Crud_Lifecycle_ShouldSucceed()
    {
        var adminToken = await GetAdminTokenAsync();
        var suffix = Guid.NewGuid().ToString("N")[..6];

        // 1. Create Parent Category
        var parentRequest = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/categories")
        {
            Content = JsonContent.Create(new CreateCategoryRequestDto(
                Name: $"Electronics {suffix}",
                Slug: $"electronics-{suffix}",
                Description: "All electronics",
                DisplayOrder: 1))
        };
        parentRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);

        var parentResp = await _client.SendAsync(parentRequest);
        parentResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var parentResult = await parentResp.Content.ReadFromJsonAsync<ApiResponse<CategoryDto>>();
        parentResult!.IsSuccess.Should().BeTrue();
        var parentId = parentResult.Data!.Id;

        // 2. Create Subcategory
        var childRequest = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/categories")
        {
            Content = JsonContent.Create(new CreateCategoryRequestDto(
                Name: $"Laptops {suffix}",
                Slug: $"laptops-{suffix}",
                Description: "Portable computers",
                ParentCategoryId: parentId,
                DisplayOrder: 1))
        };
        childRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);

        var childResp = await _client.SendAsync(childRequest);
        childResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var childResult = await childResp.Content.ReadFromJsonAsync<ApiResponse<CategoryDto>>();
        var childId = childResult!.Data!.Id;

        // 3. Verify Storefront Tree
        var treeResp = await _client.GetAsync("/api/v1/storefront/catalog/categories");
        treeResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var treeResult = await treeResp.Content.ReadFromJsonAsync<ApiResponse<IReadOnlyList<CategoryTreeDto>>>();
        treeResult!.Data.Should().Contain(c => c.Id == parentId);
        var parentInTree = treeResult.Data!.First(c => c.Id == parentId);
        parentInTree.Children.Should().Contain(c => c.Id == childId);

        // 4. Update Child Category
        var updateRequest = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/admin/categories/{childId}")
        {
            Content = JsonContent.Create(new UpdateCategoryRequestDto(
                Name: $"Gaming Laptops {suffix}",
                Slug: $"gaming-laptops-{suffix}",
                Description: "High-end gaming laptops",
                ImageUrl: null,
                ParentCategoryId: parentId,
                DisplayOrder: 2,
                IsActive: true))
        };
        updateRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var updateResp = await _client.SendAsync(updateRequest);
        updateResp.StatusCode.Should().Be(HttpStatusCode.OK);

        // 5. Delete Child Category
        var deleteChildReq = new HttpRequestMessage(HttpMethod.Delete, $"/api/v1/admin/categories/{childId}");
        deleteChildReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var deleteChildResp = await _client.SendAsync(deleteChildReq);
        deleteChildResp.StatusCode.Should().Be(HttpStatusCode.OK);

        // 6. Delete Parent Category
        var deleteParentReq = new HttpRequestMessage(HttpMethod.Delete, $"/api/v1/admin/categories/{parentId}");
        deleteParentReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var deleteParentResp = await _client.SendAsync(deleteParentReq);
        deleteParentResp.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Brand_Crud_Lifecycle_ShouldSucceed()
    {
        var adminToken = await GetAdminTokenAsync();
        var suffix = Guid.NewGuid().ToString("N")[..6];

        // 1. Create Brand
        var createRequest = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/brands")
        {
            Content = JsonContent.Create(new CreateBrandRequestDto(
                Name: $"Brand {suffix}",
                Slug: $"brand-{suffix}",
                Description: "Famous brand",
                WebsiteUrl: "https://example.com"))
        };
        createRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var createResp = await _client.SendAsync(createRequest);
        createResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var createResult = await createResp.Content.ReadFromJsonAsync<ApiResponse<BrandDto>>();
        var brandId = createResult!.Data!.Id;

        // 2. Duplicate slug check -> 409 Conflict
        var dupRequest = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/brands")
        {
            Content = JsonContent.Create(new CreateBrandRequestDto(
                Name: $"Brand Duplicate",
                Slug: $"brand-{suffix}"))
        };
        dupRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var dupResp = await _client.SendAsync(dupRequest);
        dupResp.StatusCode.Should().Be(HttpStatusCode.Conflict);

        // 3. Storefront Brand list
        var listResp = await _client.GetAsync("/api/v1/storefront/catalog/brands");
        listResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var listResult = await listResp.Content.ReadFromJsonAsync<ApiResponse<IReadOnlyList<BrandDto>>>();
        listResult!.Data.Should().Contain(b => b.Id == brandId);

        // 4. Delete Brand
        var deleteReq = new HttpRequestMessage(HttpMethod.Delete, $"/api/v1/admin/brands/{brandId}");
        deleteReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var deleteResp = await _client.SendAsync(deleteReq);
        deleteResp.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Product_FullLifecycle_Variants_SkuUniqueness_AndStorefrontFacetedSearch()
    {
        var adminToken = await GetAdminTokenAsync();
        var suffix = Guid.NewGuid().ToString("N")[..6];

        // Setup Brand & Category
        var brandReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/brands")
        {
            Content = JsonContent.Create(new CreateBrandRequestDto($"Pro Brand {suffix}", $"pro-brand-{suffix}"))
        };
        brandReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var brandResp = await _client.SendAsync(brandReq);
        var brand = (await brandResp.Content.ReadFromJsonAsync<ApiResponse<BrandDto>>())!.Data!;

        var catReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/categories")
        {
            Content = JsonContent.Create(new CreateCategoryRequestDto($"Gadgets {suffix}", $"gadgets-{suffix}"))
        };
        catReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var catResp = await _client.SendAsync(catReq);
        var category = (await catResp.Content.ReadFromJsonAsync<ApiResponse<CategoryDto>>())!.Data!;

        // 1. Create Product in Draft
        var productSlug = $"smart-watch-{suffix}";
        var prodReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/products")
        {
            Content = JsonContent.Create(new CreateProductRequestDto(
                Name: $"Smart Watch Pro {suffix}",
                Slug: productSlug,
                BasePrice: 299.99m,
                ShortDescription: "Cutting edge smartwatch",
                FullDescription: "Water resistant and long battery life",
                BrandId: brand.Id,
                IsFeatured: true,
                CategoryIds: new List<Guid> { category.Id },
                PrimaryCategoryId: category.Id))
        };
        prodReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var prodResp = await _client.SendAsync(prodReq);
        prodResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var product = (await prodResp.Content.ReadFromJsonAsync<ApiResponse<ProductDetailDto>>())!.Data!;

        // 2. Verify Draft product NOT visible in Storefront
        var sfProdResp = await _client.GetAsync($"/api/v1/storefront/catalog/products/{productSlug}");
        sfProdResp.StatusCode.Should().Be(HttpStatusCode.NotFound);

        // 3. Add Variant 1
        var sku1 = $"SW-{suffix}-BLK".ToUpperInvariant();
        var v1Req = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/products/{product.Id}/variants")
        {
            Content = JsonContent.Create(new CreateVariantRequestDto(sku1, 299.99m, CompareAtPrice: 349.99m, WeightKg: 0.15))
        };
        v1Req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var v1Resp = await _client.SendAsync(v1Req);
        v1Resp.StatusCode.Should().Be(HttpStatusCode.OK);

        // 4. Duplicate SKU test -> 409 Conflict
        var vDupReq = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/products/{product.Id}/variants")
        {
            Content = JsonContent.Create(new CreateVariantRequestDto(sku1, 319.99m))
        };
        vDupReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var vDupResp = await _client.SendAsync(vDupReq);
        vDupResp.StatusCode.Should().Be(HttpStatusCode.Conflict);

        // 5. Add Variant 2 with unique SKU
        var sku2 = $"SW-{suffix}-SLV".ToUpperInvariant();
        var v2Req = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/products/{product.Id}/variants")
        {
            Content = JsonContent.Create(new CreateVariantRequestDto(sku2, 319.99m, WeightKg: 0.15))
        };
        v2Req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var v2Resp = await _client.SendAsync(v2Req);
        v2Resp.StatusCode.Should().Be(HttpStatusCode.OK);

        // 6. Sync Specifications
        var specReq = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/admin/products/{product.Id}/specifications")
        {
            Content = JsonContent.Create(new List<SpecificationItemDto>
            {
                new("Display", "Resolution", "454x454 OLED", 0),
                new("Battery", "Capacity", "450mAh", 1)
            })
        };
        specReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var specResp = await _client.SendAsync(specReq);
        specResp.StatusCode.Should().Be(HttpStatusCode.OK);

        // 7. Publish Product
        var pubReq = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/products/{product.Id}/publish");
        pubReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var pubResp = await _client.SendAsync(pubReq);
        pubResp.StatusCode.Should().Be(HttpStatusCode.OK);

        // 8. Storefront Product by Slug
        var sfDetailResp = await _client.GetAsync($"/api/v1/storefront/catalog/products/{productSlug}");
        sfDetailResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var sfDetail = (await sfDetailResp.Content.ReadFromJsonAsync<ApiResponse<ProductDetailDto>>())!.Data!;
        sfDetail.Name.Should().Be($"Smart Watch Pro {suffix}");
        sfDetail.Variants.Should().HaveCount(2);
        sfDetail.Variants.Should().Contain(v => v.Sku == sku1);
        sfDetail.Variants.Should().Contain(v => v.Sku == sku2);
        sfDetail.Specifications.Should().HaveCount(2);

        // 9. Faceted Search Filtering
        // a. By Keyword
        var searchResp = await _client.GetAsync($"/api/v1/storefront/catalog/products?search={suffix}");
        var searchResult = (await searchResp.Content.ReadFromJsonAsync<ApiResponse<PagedList<ProductSummaryDto>>>())!.Data!;
        searchResult.Items.Should().Contain(p => p.Id == product.Id);

        // b. By Category
        var catFilterResp = await _client.GetAsync($"/api/v1/storefront/catalog/products?categoryId={category.Id}");
        var catFilterResult = (await catFilterResp.Content.ReadFromJsonAsync<ApiResponse<PagedList<ProductSummaryDto>>>())!.Data!;
        catFilterResult.Items.Should().Contain(p => p.Id == product.Id);

        // c. By Brand
        var brandFilterResp = await _client.GetAsync($"/api/v1/storefront/catalog/products?brandId={brand.Id}");
        var brandFilterResult = (await brandFilterResp.Content.ReadFromJsonAsync<ApiResponse<PagedList<ProductSummaryDto>>>())!.Data!;
        brandFilterResult.Items.Should().Contain(p => p.Id == product.Id);

        // d. By Price Range Match
        var priceMatchResp = await _client.GetAsync($"/api/v1/storefront/catalog/products?minPrice=200&maxPrice=350");
        var priceMatchResult = (await priceMatchResp.Content.ReadFromJsonAsync<ApiResponse<PagedList<ProductSummaryDto>>>())!.Data!;
        priceMatchResult.Items.Should().Contain(p => p.Id == product.Id);

        // e. By Price Range Exclude
        var priceExclResp = await _client.GetAsync($"/api/v1/storefront/catalog/products?search={suffix}&minPrice=500");
        var priceExclResult = (await priceExclResp.Content.ReadFromJsonAsync<ApiResponse<PagedList<ProductSummaryDto>>>())!.Data!;
        priceExclResult.Items.Should().NotContain(p => p.Id == product.Id);
    }

    [Fact]
    public async Task Catalog_Authorization_Rules_ShouldBeEnforced()
    {
        // 1. Unauthenticated request to admin products -> 401 Unauthorized
        var unauthResp = await _client.GetAsync("/api/v1/admin/products");
        unauthResp.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        // 2. Normal customer token -> 403 Forbidden
        var email = $"customer_{Guid.NewGuid():N}@example.com";
        var regResp = await _client.PostAsJsonAsync("/api/v1/auth/register", new RegisterRequestDto(email, "Password123!", "Normal", "User", null));
        var regResult = await regResp.Content.ReadFromJsonAsync<ApiResponse<AuthResponseDto>>();
        var customerToken = regResult!.Data!.AccessToken;

        var forbiddenReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/products")
        {
            Content = JsonContent.Create(new CreateProductRequestDto("Test", "test-forbidden", 10m))
        };
        forbiddenReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", customerToken);
        var forbiddenResp = await _client.SendAsync(forbiddenReq);
        forbiddenResp.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        // 3. Storefront products accessible publicly -> 200 OK
        var publicResp = await _client.GetAsync("/api/v1/storefront/catalog/products");
        publicResp.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Storefront_PersianSearch_WithArabicCharactersAndZwnj_ShouldMatchProducts()
    {
        // 1. Search with Arabic Kaf "كاله" should find Kalleh products (stored as "کاله")
        var arabicKafResp = await _client.GetAsync("/api/v1/storefront/catalog/products?search=%D9%83%D8%A7%D9%84%D9%87"); // "كاله"
        arabicKafResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var arabicKafResult = (await arabicKafResp.Content.ReadFromJsonAsync<ApiResponse<PagedList<ProductSummaryDto>>>())!.Data!;
        arabicKafResult.Items.Should().NotBeEmpty();
        arabicKafResult.Items.Should().AllSatisfy(p => (p.Name + p.BrandName).Should().Contain("کاله"));

        // 2. Search with regular space "گوجه فرنگی" should find "گوجه‌فرنگی" (stored with ZWNJ)
        var spaceResp = await _client.GetAsync("/api/v1/storefront/catalog/products?search=" + Uri.EscapeDataString("گوجه فرنگی"));
        spaceResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var spaceResult = (await spaceResp.Content.ReadFromJsonAsync<ApiResponse<PagedList<ProductSummaryDto>>>())!.Data!;
        spaceResult.Items.Should().NotBeEmpty();
        spaceResult.Items.Should().Contain(p => p.Name.Contains("گوجه"));

        // 3. Verify DTO compatibility properties: Price, CompareAtPrice, PrimaryCategoryName, IsAvailable
        var firstItem = spaceResult.Items[0];
        firstItem.Price.Should().Be(firstItem.BasePrice);
        firstItem.PrimaryCategoryName.Should().NotBeNullOrWhiteSpace();
        firstItem.IsAvailable.Should().BeTrue();
    }

    [Fact]
    public async Task Storefront_SearchAutocomplete_ShouldReturnMatchingProductsCategoriesAndBrands()
    {
        // 1. Autocomplete for "کاله"
        var resp = await _client.GetAsync("/api/v1/storefront/catalog/search/autocomplete?q=" + Uri.EscapeDataString("کاله"));
        resp.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = (await resp.Content.ReadFromJsonAsync<ApiResponse<SearchAutocompleteResultDto>>())!.Data!;

        result.Query.Should().Be("کاله");
        result.Products.Should().NotBeEmpty();
        result.Brands.Should().Contain(b => b.Name == "کاله");

        // 2. Autocomplete with Arabic Kaf "كاله"
        var arabicResp = await _client.GetAsync("/api/v1/storefront/catalog/search/autocomplete?q=" + Uri.EscapeDataString("كاله"));
        arabicResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var arabicResult = (await arabicResp.Content.ReadFromJsonAsync<ApiResponse<SearchAutocompleteResultDto>>())!.Data!;
        arabicResult.Products.Should().NotBeEmpty();

        // 3. Autocomplete for category "میوه"
        var catResp = await _client.GetAsync("/api/v1/storefront/catalog/search/autocomplete?q=" + Uri.EscapeDataString("میوه"));
        catResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var catResult = (await catResp.Content.ReadFromJsonAsync<ApiResponse<SearchAutocompleteResultDto>>())!.Data!;
        catResult.Categories.Should().Contain(c => c.Name.Contains("میوه"));
    }

    [Fact]
    public async Task Storefront_FacetedFilters_InStock_OnSale_AndSorting_ShouldFilterCorrectly()
    {
        // 1. InStock filter
        var inStockResp = await _client.GetAsync("/api/v1/storefront/catalog/products?inStock=true&pageSize=20");
        inStockResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var inStockResult = (await inStockResp.Content.ReadFromJsonAsync<ApiResponse<PagedList<ProductSummaryDto>>>())!.Data!;
        inStockResult.Items.Should().NotBeEmpty();
        inStockResult.Items.Should().AllSatisfy(p => p.IsAvailable.Should().BeTrue());

        // 2. OnSale filter
        var onSaleResp = await _client.GetAsync("/api/v1/storefront/catalog/products?onSale=true&pageSize=20");
        onSaleResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var onSaleResult = (await onSaleResp.Content.ReadFromJsonAsync<ApiResponse<PagedList<ProductSummaryDto>>>())!.Data!;
        onSaleResult.Items.Should().NotBeEmpty();
        onSaleResult.Items.Should().AllSatisfy(p =>
        {
            p.CompareAtPrice.Should().NotBeNull();
            p.CompareAtPrice!.Value.Should().BeGreaterThan(p.BasePrice);
        });

        // 3. Sorting by Price Ascending
        var priceAscResp = await _client.GetAsync("/api/v1/storefront/catalog/products?sortBy=price_asc&pageSize=10");
        priceAscResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var priceAscResult = (await priceAscResp.Content.ReadFromJsonAsync<ApiResponse<PagedList<ProductSummaryDto>>>())!.Data!;
        priceAscResult.Items.Should().BeInAscendingOrder(p => p.BasePrice);

        // 4. Sorting by Price Descending
        var priceDescResp = await _client.GetAsync("/api/v1/storefront/catalog/products?sortBy=price_desc&pageSize=10");
        priceDescResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var priceDescResult = (await priceDescResp.Content.ReadFromJsonAsync<ApiResponse<PagedList<ProductSummaryDto>>>())!.Data!;
        priceDescResult.Items.Should().BeInDescendingOrder(p => p.BasePrice);
    }
}

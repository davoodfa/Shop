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
    public async Task Category_Image_Upload_And_Management_ShouldSucceed()
    {
        var adminToken = await GetAdminTokenAsync();
        var suffix = Guid.NewGuid().ToString("N")[..6];

        // 1. Create Category with initial ImageUrl
        var createRequest = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/categories")
        {
            Content = JsonContent.Create(new CreateCategoryRequestDto(
                Name: $"Dairy {suffix}",
                Slug: $"dairy-{suffix}",
                Description: "Fresh dairy products",
                ImageUrl: "/uploads/categories/dairy-and-eggs.webp",
                DisplayOrder: 1))
        };
        createRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var createResp = await _client.SendAsync(createRequest);
        createResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var createResult = await createResp.Content.ReadFromJsonAsync<ApiResponse<CategoryDto>>();
        createResult!.IsSuccess.Should().BeTrue();
        var categoryId = createResult.Data!.Id;
        createResult.Data.ImageUrl.Should().Be("/uploads/categories/dairy-and-eggs.webp");

        // 2. Standalone image upload via /api/v1/admin/categories/upload-image
        byte[] pngBytes = new byte[] {
            0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A,
            0x00, 0x00, 0x00, 0x0D, 0x49, 0x48, 0x44, 0x52,
            0x00, 0x00, 0x00, 0x01, 0x00, 0x00, 0x00, 0x01,
            0x08, 0x06, 0x00, 0x00, 0x00, 0x1F, 0x15, 0xC4, 0x89,
            0x00, 0x00, 0x00, 0x0A, 0x49, 0x44, 0x41, 0x54,
            0x78, 0x9C, 0x63, 0x00, 0x01, 0x00, 0x00, 0x05, 0x00, 0x01, 0x0D, 0x0A, 0x2D, 0xB4,
            0x00, 0x00, 0x00, 0x00, 0x49, 0x45, 0x4E, 0x44,
            0xAE, 0x42, 0x60, 0x82
        };

        using (var uploadContent = new MultipartFormDataContent())
        {
            var fileContent = new ByteArrayContent(pngBytes);
            fileContent.Headers.ContentType = new MediaTypeHeaderValue("image/png");
            uploadContent.Add(fileContent, "file", "category-icon.png");

            var uploadReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/categories/upload-image")
            {
                Content = uploadContent
            };
            uploadReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
            var uploadResp = await _client.SendAsync(uploadReq);
            uploadResp.StatusCode.Should().Be(HttpStatusCode.OK);
            var uploadResult = await uploadResp.Content.ReadFromJsonAsync<ApiResponse<CategoryUploadedImageDto>>();
            uploadResult!.IsSuccess.Should().BeTrue();
            uploadResult.Data!.ImageUrl.Should().StartWith("/uploads/categories/");
        }

        // 3. Upload image directly to category via /api/v1/admin/categories/{id}/image
        using (var directContent = new MultipartFormDataContent())
        {
            var fileContent = new ByteArrayContent(pngBytes);
            fileContent.Headers.ContentType = new MediaTypeHeaderValue("image/png");
            directContent.Add(fileContent, "file", "direct-category.png");

            var directReq = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/categories/{categoryId}/image")
            {
                Content = directContent
            };
            directReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
            var directResp = await _client.SendAsync(directReq);
            directResp.StatusCode.Should().Be(HttpStatusCode.OK);
            var directResult = await directResp.Content.ReadFromJsonAsync<ApiResponse<CategoryDto>>();
            directResult!.IsSuccess.Should().BeTrue();
            directResult.Data!.ImageUrl.Should().StartWith("/uploads/categories/");
        }

        // 4. Delete category image via DELETE /api/v1/admin/categories/{id}/image
        var deleteImgReq = new HttpRequestMessage(HttpMethod.Delete, $"/api/v1/admin/categories/{categoryId}/image");
        deleteImgReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var deleteImgResp = await _client.SendAsync(deleteImgReq);
        deleteImgResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var deleteImgResult = await deleteImgResp.Content.ReadFromJsonAsync<ApiResponse<CategoryDto>>();
        deleteImgResult!.IsSuccess.Should().BeTrue();
        deleteImgResult.Data!.ImageUrl.Should().BeNull();

        // 5. Update category with new ImageUrl via PUT
        var updateReq = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/admin/categories/{categoryId}")
        {
            Content = JsonContent.Create(new UpdateCategoryRequestDto(
                Name: $"Dairy Updated {suffix}",
                Slug: $"dairy-updated-{suffix}",
                Description: "Updated dairy",
                ImageUrl: "/uploads/categories/updated.webp",
                ParentCategoryId: null,
                DisplayOrder: 3,
                IsActive: true))
        };
        updateReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var updateResp = await _client.SendAsync(updateReq);
        updateResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var updateResult = await updateResp.Content.ReadFromJsonAsync<ApiResponse<CategoryDto>>();
        updateResult!.IsSuccess.Should().BeTrue();
        updateResult.Data!.ImageUrl.Should().Be("/uploads/categories/updated.webp");

        // Cleanup
        var deleteReq = new HttpRequestMessage(HttpMethod.Delete, $"/api/v1/admin/categories/{categoryId}");
        deleteReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        await _client.SendAsync(deleteReq);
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

        // 6. Create Attributes & Sync Specifications
        var attr1Req = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/attributes")
        {
            Content = JsonContent.Create(new CreateAttributeRequestDto($"res-{suffix}", "Resolution", "Display", Shop.Domain.Modules.Catalog.AttributeUsageType.Specification, 0, new List<string> { "454x454 OLED" }))
        };
        attr1Req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var attr1Resp = await _client.SendAsync(attr1Req);
        attr1Resp.StatusCode.Should().Be(HttpStatusCode.OK);
        var attr1 = (await attr1Resp.Content.ReadFromJsonAsync<ApiResponse<ProductAttributeDto>>())!.Data!;

        var attr2Req = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/attributes")
        {
            Content = JsonContent.Create(new CreateAttributeRequestDto($"cap-{suffix}", "Capacity", "Battery", Shop.Domain.Modules.Catalog.AttributeUsageType.Specification, 1, new List<string> { "450mAh" }))
        };
        attr2Req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var attr2Resp = await _client.SendAsync(attr2Req);
        attr2Resp.StatusCode.Should().Be(HttpStatusCode.OK);
        var attr2 = (await attr2Resp.Content.ReadFromJsonAsync<ApiResponse<ProductAttributeDto>>())!.Data!;

        var specReq = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/admin/products/{product.Id}/specifications")
        {
            Content = JsonContent.Create(new List<SpecificationItemDto>
            {
                new(attr1.Id, attr1.Values[0].Id, 0),
                new(attr2.Id, attr2.Values[0].Id, 1)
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

    [Fact]
    public async Task UpdateProduct_WithExistingAndSoftDeletedCategories_ShouldSucceed()
    {
        var adminToken = await GetAdminTokenAsync();
        var suffix = Guid.NewGuid().ToString("N")[..6];

        // Create two categories
        var cat1Req = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/categories")
        {
            Content = JsonContent.Create(new CreateCategoryRequestDto($"Cat A {suffix}", $"cat-a-{suffix}"))
        };
        cat1Req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var cat1 = (await (await _client.SendAsync(cat1Req)).Content.ReadFromJsonAsync<ApiResponse<CategoryDto>>())!.Data!;

        var cat2Req = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/categories")
        {
            Content = JsonContent.Create(new CreateCategoryRequestDto($"Cat B {suffix}", $"cat-b-{suffix}"))
        };
        cat2Req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var cat2 = (await (await _client.SendAsync(cat2Req)).Content.ReadFromJsonAsync<ApiResponse<CategoryDto>>())!.Data!;

        // Create product with cat1
        var createReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/products")
        {
            Content = JsonContent.Create(new CreateProductRequestDto(
                Name: $"Test Product {suffix}",
                Slug: $"test-product-{suffix}",
                BasePrice: 100000m,
                ShortDescription: "Short",
                FullDescription: "Full",
                BrandId: null,
                IsFeatured: false,
                CategoryIds: new List<Guid> { cat1.Id },
                PrimaryCategoryId: cat1.Id))
        };
        createReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var createResp = await _client.SendAsync(createReq);
        createResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var product = (await createResp.Content.ReadFromJsonAsync<ApiResponse<ProductDetailDto>>())!.Data!;

        // 1. Update keeping cat1 and adding cat2 (previously threw EF tracking conflict)
        var update1Req = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/admin/products/{product.Id}")
        {
            Content = JsonContent.Create(new UpdateProductRequestDto(
                Name: $"Test Product Updated {suffix}",
                Slug: $"test-product-{suffix}",
                BasePrice: 120000m,
                ShortDescription: "Short 2",
                FullDescription: "Full 2",
                BrandId: null,
                IsFeatured: true,
                MetaTitle: null,
                MetaDescription: null,
                MetaKeywords: null,
                CategoryIds: new List<Guid> { cat1.Id, cat2.Id },
                PrimaryCategoryId: cat2.Id))
        };
        update1Req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var update1Resp = await _client.SendAsync(update1Req);
        update1Resp.StatusCode.Should().Be(HttpStatusCode.OK);
        var updated1 = (await update1Resp.Content.ReadFromJsonAsync<ApiResponse<ProductDetailDto>>())!.Data!;
        updated1.Categories.Should().HaveCount(2);
        updated1.Categories.Should().ContainSingle(c => c.CategoryId == cat2.Id && c.IsPrimary);

        // 2. Update removing cat1 (soft-deletes ProductCategory)
        var update2Req = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/admin/products/{product.Id}")
        {
            Content = JsonContent.Create(new UpdateProductRequestDto(
                Name: $"Test Product Updated {suffix}",
                Slug: $"test-product-{suffix}",
                BasePrice: 120000m,
                ShortDescription: "Short 2",
                FullDescription: "Full 2",
                BrandId: null,
                IsFeatured: true,
                MetaTitle: null,
                MetaDescription: null,
                MetaKeywords: null,
                CategoryIds: new List<Guid> { cat2.Id },
                PrimaryCategoryId: cat2.Id))
        };
        update2Req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var update2Resp = await _client.SendAsync(update2Req);
        update2Resp.StatusCode.Should().Be(HttpStatusCode.OK);
        var updated2 = (await update2Resp.Content.ReadFromJsonAsync<ApiResponse<ProductDetailDto>>())!.Data!;
        updated2.Categories.Should().ContainSingle(c => c.CategoryId == cat2.Id);

        // 3. Update re-adding cat1 (restores soft-deleted ProductCategory)
        var update3Req = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/admin/products/{product.Id}")
        {
            Content = JsonContent.Create(new UpdateProductRequestDto(
                Name: $"Test Product Updated {suffix}",
                Slug: $"test-product-{suffix}",
                BasePrice: 120000m,
                ShortDescription: "Short 2",
                FullDescription: "Full 2",
                BrandId: null,
                IsFeatured: true,
                MetaTitle: null,
                MetaDescription: null,
                MetaKeywords: null,
                CategoryIds: new List<Guid> { cat1.Id, cat2.Id },
                PrimaryCategoryId: cat1.Id))
        };
        update3Req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var update3Resp = await _client.SendAsync(update3Req);
        update3Resp.StatusCode.Should().Be(HttpStatusCode.OK);
        var updated3 = (await update3Resp.Content.ReadFromJsonAsync<ApiResponse<ProductDetailDto>>())!.Data!;
        updated3.Categories.Should().HaveCount(2);
        updated3.Categories.Should().ContainSingle(c => c.CategoryId == cat1.Id && c.IsPrimary);
    }
}

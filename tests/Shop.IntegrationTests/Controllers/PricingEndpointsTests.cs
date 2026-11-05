using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using Shop.Api.Common;
using Shop.Application.Modules.Catalog;
using Shop.Application.Modules.Identity;
using Shop.Application.Modules.Pricing;
using Shop.Domain.Modules.Pricing;
using Xunit;

namespace Shop.IntegrationTests.Controllers;

public class PricingEndpointsTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public PricingEndpointsTests(CustomWebApplicationFactory factory)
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
    public async Task TaxRule_Crud_Lifecycle_ShouldSucceed()
    {
        var adminToken = await GetAdminTokenAsync();
        var suffix = Guid.NewGuid().ToString("N")[..6];

        // 1. Create Tax Rule
        var createReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/pricing/tax-rules")
        {
            Content = JsonContent.Create(new CreateTaxRuleRequestDto($"VAT {suffix}", 10.00m, IsDefault: true))
        };
        createReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var createResp = await _client.SendAsync(createReq);
        createResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var rule = (await createResp.Content.ReadFromJsonAsync<ApiResponse<TaxRuleDto>>())!.Data!;
        rule.Name.Should().Be($"VAT {suffix}");
        rule.RatePercentage.Should().Be(10.00m);
        rule.IsDefault.Should().BeTrue();

        // 2. Update Tax Rule
        var updateReq = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/admin/pricing/tax-rules/{rule.Id}")
        {
            Content = JsonContent.Create(new UpdateTaxRuleRequestDto($"VAT Updated {suffix}", 12.00m, IsDefault: true, IsActive: true))
        };
        updateReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var updateResp = await _client.SendAsync(updateReq);
        updateResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var updatedRule = (await updateResp.Content.ReadFromJsonAsync<ApiResponse<TaxRuleDto>>())!.Data!;
        updatedRule.RatePercentage.Should().Be(12.00m);

        // 3. Delete Tax Rule
        var delReq = new HttpRequestMessage(HttpMethod.Delete, $"/api/v1/admin/pricing/tax-rules/{rule.Id}");
        delReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var delResp = await _client.SendAsync(delReq);
        delResp.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task BackendPricing_Calculation_ShouldApplyDiscountAndTaxCorrectly()
    {
        var adminToken = await GetAdminTokenAsync();
        var suffix = Guid.NewGuid().ToString("N")[..6].ToLowerInvariant();

        // 1. Ensure a default 10% tax rule exists
        var taxReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/pricing/tax-rules")
        {
            Content = JsonContent.Create(new CreateTaxRuleRequestDto($"VAT Standard {suffix}", 10.00m, IsDefault: true))
        };
        taxReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var taxResp = await _client.SendAsync(taxReq);
        taxResp.StatusCode.Should().Be(HttpStatusCode.OK);

        // 2. Create Product and Variant ($200 base price)
        var prodReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/products")
        {
            Content = JsonContent.Create(new CreateProductRequestDto($"Product {suffix}", $"prod-price-{suffix}", 200.00m))
        };
        prodReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var prodResp = await _client.SendAsync(prodReq);
        var product = (await prodResp.Content.ReadFromJsonAsync<ApiResponse<ProductDetailDto>>())!.Data!;

        var sku = $"PRC-{suffix}".ToUpperInvariant();
        var varReq = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/products/{product.Id}/variants")
        {
            Content = JsonContent.Create(new CreateVariantRequestDto(sku, 200.00m))
        };
        varReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var varResp = await _client.SendAsync(varReq);
        varResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var variant = (await varResp.Content.ReadFromJsonAsync<ApiResponse<ProductVariantDto>>())!.Data!;

        // 3. Create 20% discount Price Rule for this variant
        var ruleReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/pricing/rules")
        {
            Content = JsonContent.Create(new CreatePriceRuleRequestDto(
                Name: $"Promo 20% {suffix}",
                ProductVariantId: variant.Id,
                DiscountType: DiscountType.Percentage,
                DiscountValue: 20.00m,
                Priority: 10))
        };
        ruleReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var ruleResp = await _client.SendAsync(ruleReq);
        ruleResp.StatusCode.Should().Be(HttpStatusCode.OK);

        // 4. Storefront Calculate Price endpoint
        var calcResp = await _client.GetAsync($"/api/v1/storefront/pricing/{variant.Id}");
        calcResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var calcResult = (await calcResp.Content.ReadFromJsonAsync<ApiResponse<CalculatedPriceDto>>())!.Data!;

        calcResult.ProductVariantId.Should().Be(variant.Id);
        calcResult.BasePrice.Should().Be(200.00m);
        calcResult.DiscountAmount.Should().Be(40.00m); // 20% of 200 = 40.00
        calcResult.PriceBeforeTax.Should().Be(160.00m); // 200 - 40 = 160.00
        calcResult.TaxRatePercentage.Should().Be(10.00m);
        calcResult.TaxAmount.Should().Be(16.00m); // 10% of 160 = 16.00
        calcResult.FinalPrice.Should().Be(176.00m); // 160 + 16 = 176.00
        calcResult.Currency.Should().Be("USD");
        calcResult.AppliedRuleName.Should().Be($"Promo 20% {suffix}");
    }
}

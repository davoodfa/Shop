using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using Shop.Api.Common;
using Shop.Api.Controllers.Admin;
using Shop.Api.Controllers.Storefront;
using Shop.Application.Common;
using Shop.Application.Modules.Catalog;
using Shop.Application.Modules.Identity;
using Shop.Application.Modules.Reports;
using Xunit;

namespace Shop.IntegrationTests.Controllers;

public class ReviewsAndReportingIntegrationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public ReviewsAndReportingIntegrationTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    private async Task<string> GetAdminTokenAsync()
    {
        var loginResponse = await _client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequestDto("admin@shop.local", "Admin@123456"));
        var loginResult = await loginResponse.Content.ReadFromJsonAsync<ApiResponse<AuthResponseDto>>();
        return loginResult!.Data!.AccessToken;
    }

    private async Task<(string Token, Guid CustomerId)> RegisterAndLoginCustomerAsync(string suffix)
    {
        var email = $"customer_{suffix}@shop.local";
        var regDto = new RegisterRequestDto(email, "Password@123", "کاربر", suffix, "09120000000");
        await _client.PostAsJsonAsync("/api/v1/auth/register", regDto);

        var loginResponse = await _client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequestDto(email, "Password@123"));
        var loginResult = await loginResponse.Content.ReadFromJsonAsync<ApiResponse<AuthResponseDto>>();
        return (loginResult!.Data!.AccessToken, loginResult.Data.User.Id);
    }

    private async Task<Guid> GetSampleProductIdAsync()
    {
        var response = await _client.GetAsync("/api/v1/storefront/catalog/products?pageSize=1");
        var result = await response.Content.ReadFromJsonAsync<ApiResponse<PagedList<ProductSummaryDto>>>();
        if (result?.Data?.Items != null && result.Data.Items.Count > 0)
        {
            return result.Data.Items.First().Id;
        }

        // If catalog is empty in this test db instance, create one via Admin
        var adminToken = await GetAdminTokenAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);

        var createCatRes = await _client.PostAsJsonAsync("/api/v1/admin/categories", new CreateCategoryRequestDto(
            "دسته تستی", $"cat-{Guid.NewGuid():N}"[..10], "توضیح", null, null, 1));
        var catResult = await createCatRes.Content.ReadFromJsonAsync<ApiResponse<CategoryDto>>();

        var createProdRes = await _client.PostAsJsonAsync("/api/v1/admin/products", new CreateProductRequestDto(
            $"محصول تستی {Guid.NewGuid():N}"[..15],
            $"prod-{Guid.NewGuid():N}"[..12],
            150000m,
            "توضیح کوتاه",
            "توضیح کامل",
            null,
            false,
            null,
            null,
            new List<Guid> { catResult!.Data!.Id }));

        var prodResult = await createProdRes.Content.ReadFromJsonAsync<ApiResponse<ProductDetailDto>>();
        return prodResult!.Data!.Id;
    }

    [Fact]
    public async Task Reviews_Submit_DuplicatePrevention_And_AdminApprove()
    {
        var productId = await GetSampleProductIdAsync();
        var (customerToken, _) = await RegisterAndLoginCustomerAsync(Guid.NewGuid().ToString("N")[..6]);

        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", customerToken);

        // 1. Submit review
        var submitRequest = new SubmitReviewRequestDto(5, "عالی و باکیفیت", "از خریدم کاملاً راضی هستم و کیفیت محصول فوق‌العاده است.");
        var submitResponse = await _client.PostAsJsonAsync($"/api/v1/storefront/catalog/products/{productId}/reviews", submitRequest);
        submitResponse.StatusCode.Should().Be(HttpStatusCode.Created);

        var submitResult = await submitResponse.Content.ReadFromJsonAsync<ApiResponse<ProductReviewItemDto>>();
        var reviewId = submitResult!.Data!.Id;

        // 2. Prevent duplicate review
        var dupResponse = await _client.PostAsJsonAsync($"/api/v1/storefront/catalog/products/{productId}/reviews", submitRequest);
        dupResponse.StatusCode.Should().Be(HttpStatusCode.Conflict);

        // 3. Admin moderation: approve review
        var adminToken = await GetAdminTokenAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);

        var approveResponse = await _client.PutAsJsonAsync($"/api/v1/admin/reviews/{reviewId}/status", new UpdateReviewStatusRequestDto("Approved"));
        approveResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        // 4. Verify review appears in public storefront
        _client.DefaultRequestHeaders.Authorization = null;
        var summaryResponse = await _client.GetAsync($"/api/v1/storefront/catalog/products/{productId}/reviews");
        summaryResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var summaryResult = await summaryResponse.Content.ReadFromJsonAsync<ApiResponse<ProductReviewsSummaryDto>>();
        summaryResult!.Data!.TotalReviews.Should().BeGreaterOrEqualTo(1);
        summaryResult.Data.Reviews.Items.Any(r => r.Id == reviewId).Should().BeTrue();
    }

    [Fact]
    public async Task Reports_AllEndpoints_ShouldReturnValidData()
    {
        var adminToken = await GetAdminTokenAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);

        // Sales Report
        var salesRes = await _client.GetAsync("/api/v1/admin/reports/sales");
        salesRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var sales = await salesRes.Content.ReadFromJsonAsync<ApiResponse<SalesReportDto>>();
        sales!.IsSuccess.Should().BeTrue();

        // Orders Report
        var ordersRes = await _client.GetAsync("/api/v1/admin/reports/orders");
        ordersRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var orders = await ordersRes.Content.ReadFromJsonAsync<ApiResponse<OrderReportDto>>();
        orders!.IsSuccess.Should().BeTrue();

        // Products Performance
        var prodRes = await _client.GetAsync("/api/v1/admin/reports/products");
        var prodBody = await prodRes.Content.ReadAsStringAsync();
        prodRes.StatusCode.Should().Be(HttpStatusCode.OK, because: prodBody);
        var prods = await prodRes.Content.ReadFromJsonAsync<ApiResponse<ProductPerformanceReportDto>>();
        prods!.IsSuccess.Should().BeTrue();

        // Inventory Report
        var invRes = await _client.GetAsync("/api/v1/admin/reports/inventory");
        invRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var inv = await invRes.Content.ReadFromJsonAsync<ApiResponse<InventoryReportDto>>();
        inv!.IsSuccess.Should().BeTrue();

        // Customer Report
        var custRes = await _client.GetAsync("/api/v1/admin/reports/customers");
        custRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var cust = await custRes.Content.ReadFromJsonAsync<ApiResponse<CustomerReportDto>>();
        cust!.IsSuccess.Should().BeTrue();

        // Financial Summary
        var finRes = await _client.GetAsync("/api/v1/admin/reports/financial");
        finRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var fin = await finRes.Content.ReadFromJsonAsync<ApiResponse<FinancialSummaryDto>>();
        fin!.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task Reports_BackgroundExport_ShouldEnqueueAndProcess()
    {
        var adminToken = await GetAdminTokenAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);

        var exportReq = new EnqueueExportRequestDto("SalesReport", "CSV");
        var enqueueRes = await _client.PostAsJsonAsync("/api/v1/admin/reports/export", exportReq);
        enqueueRes.StatusCode.Should().Be(HttpStatusCode.Accepted);

        var enqueueResult = await enqueueRes.Content.ReadFromJsonAsync<ApiResponse<ReportExportStatusDto>>();
        var exportId = enqueueResult!.Data!.ExportId;

        // Give background service a short moment to process
        await Task.Delay(100);

        var checkRes = await _client.GetAsync($"/api/v1/admin/reports/export/{exportId}");
        checkRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var checkResult = await checkRes.Content.ReadFromJsonAsync<ApiResponse<ReportExportStatusDto>>();
        checkResult!.Data!.ExportId.Should().Be(exportId);
    }
}

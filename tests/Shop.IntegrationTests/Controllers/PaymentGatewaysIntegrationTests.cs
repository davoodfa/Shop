using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Shop.Api.Common;
using Shop.Application.Modules.Payments;
using Xunit;

namespace Shop.IntegrationTests.Controllers;

public class PaymentGatewaysIntegrationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;
    private readonly CustomWebApplicationFactory _factory;
    private readonly JsonSerializerOptions _jsonOptions;

    public PaymentGatewaysIntegrationTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
        _jsonOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
    }

    private async Task<string> GetAdminTokenAsync()
    {
        var loginResponse = await _client.PostAsJsonAsync("/api/v1/auth/login", new Shop.Application.Modules.Identity.LoginRequestDto("admin@shop.local", "Admin@123456"));
        loginResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var authResult = await loginResponse.Content.ReadFromJsonAsync<ApiResponse<Shop.Application.Modules.Identity.AuthResponseDto>>(_jsonOptions);
        return authResult!.Data!.AccessToken;
    }

    [Fact]
    public async Task GetGateways_ShouldReturnSeededGateways_IncludingZibal()
    {
        var token = await GetAdminTokenAsync();
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await client.GetAsync("/api/v1/admin/payments/gateways");
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var result = await response.Content.ReadFromJsonAsync<ApiResponse<IReadOnlyList<PaymentGatewayDto>>>(_jsonOptions);
        result.Should().NotBeNull();
        result!.Data.Should().NotBeNull();
        result.Data!.Should().Contain(g => g.ProviderType == "Zibal" && g.Name == "zibal");

        var zibal = result.Data!.First(g => g.ProviderType == "Zibal");
        zibal.DisplayName.Should().Contain("زیبال");
        zibal.IsActive.Should().BeTrue();
        if (!string.IsNullOrEmpty(zibal.ApiKey))
        {
            zibal.ApiKey.Should().Be("••••••••");
        }
        if (!string.IsNullOrEmpty(zibal.Password))
        {
            zibal.Password.Should().Be("••••••••");
        }
        zibal.TerminalId.Should().BeNull();
        zibal.Username.Should().BeNull();
        zibal.AdditionalSettingsJson.Should().BeNull();
    }

    [Fact]
    public async Task StorefrontProviders_ShouldExposeSandboxFlag_FromConfiguredGateways()
    {
        var token = await GetAdminTokenAsync();
        var adminClient = _factory.CreateClient();
        adminClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // A live (non-sandbox) Zibal gateway configured by the operator
        var liveGatewayName = $"live-zibal-{Guid.NewGuid():N}"[..15];
        var createLive = await adminClient.PostAsJsonAsync("/api/v1/admin/payments/gateways", new CreatePaymentGatewayDto(
            Name: liveGatewayName,
            DisplayName: "درگاه زیبال عملیاتی",
            ProviderType: "Zibal",
            MerchantId: "LIVE-0001",
            IsSandbox: false,
            IsActive: true,
            IsDefault: false,
            DisplayOrder: 20));
        createLive.StatusCode.Should().Be(HttpStatusCode.Created);

        var providersResp = await _client.GetAsync("/api/v1/storefront/payments/providers");
        providersResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var providers = (await providersResp.Content
            .ReadFromJsonAsync<ApiResponse<IReadOnlyList<PaymentProviderDto>>>(_jsonOptions))!.Data!;

        // The seeded sandbox gateways must advertise the sandbox flag so the storefront can label them.
        providers.Should().Contain(p => p.Name == "zarinpal" && p.IsSandbox);
        providers.Should().Contain(p => p.Name == "zibal" && p.IsSandbox);

        // The operator-configured live gateway must be offered as non-sandbox.
        providers.Should().Contain(p => p.Name == liveGatewayName && !p.IsSandbox);
    }

    [Fact]
    public async Task CreateGateway_AsanPardakhtOrSadad_ShouldSucceed()
    {
        var token = await GetAdminTokenAsync();
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var newGatewayName = $"test-gw-{Guid.NewGuid():N}"[..15];
        var createDto = new CreatePaymentGatewayDto(
            Name: newGatewayName,
            DisplayName: "درگاه تست آسان‌پرداخت جدید",
            ProviderType: "AsanPardakht",
            MerchantId: "AP-998877",
            Description: "درگاه اختصاصی تست",
            TerminalId: "TERM-1234",
            IsSandbox: true,
            IsActive: true,
            IsDefault: false,
            DisplayOrder: 10
        );

        var createResp = await client.PostAsJsonAsync("/api/v1/admin/payments/gateways", createDto);
        createResp.StatusCode.Should().Be(HttpStatusCode.Created);

        var created = (await createResp.Content.ReadFromJsonAsync<ApiResponse<PaymentGatewayDto>>(_jsonOptions))!.Data!;
        created.Name.Should().Be(newGatewayName);
        created.DisplayName.Should().Be(createDto.DisplayName);

        // Verify it can be retrieved by id
        var getResp = await client.GetAsync($"/api/v1/admin/payments/gateways/{created.Id}");
        getResp.StatusCode.Should().Be(HttpStatusCode.OK);

        // Toggle status
        var patchResp = await client.PatchAsync($"/api/v1/admin/payments/gateways/{created.Id}/toggle-status", null);
        patchResp.StatusCode.Should().Be(HttpStatusCode.OK);

        // Delete
        var delResp = await client.DeleteAsync($"/api/v1/admin/payments/gateways/{created.Id}");
        delResp.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    private record AuthSuccessResponseDto(string AccessToken, string RefreshToken, DateTime ExpiresAtUtc, object User);
}

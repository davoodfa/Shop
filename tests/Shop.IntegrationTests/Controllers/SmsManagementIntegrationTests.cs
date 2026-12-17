using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using Shop.Api.Common;
using Shop.Api.Controllers.Admin;
using Shop.Application.Modules.Identity;
using Shop.Application.Modules.Notifications;
using Xunit;

namespace Shop.IntegrationTests.Controllers;

public class SmsManagementIntegrationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public SmsManagementIntegrationTests(CustomWebApplicationFactory factory)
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
    public async Task AdminSms_SettingsLifecycle_And_Masking_ShouldWorkSecurely()
    {
        var token = await GetAdminTokenAsync();

        // 1. GET settings
        var getReq = new HttpRequestMessage(HttpMethod.Get, "/api/v1/admin/sms/settings");
        getReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var getResp = await _client.SendAsync(getReq);
        getResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var initialSettings = (await getResp.Content.ReadFromJsonAsync<ApiResponse<SmsSettingsDto>>())!.Data!;
        initialSettings.ProviderName.Should().Be("SmsIr");

        // 2. PUT settings (Set API Key and activate sandbox)
        var updateReq = new HttpRequestMessage(HttpMethod.Put, "/api/v1/admin/sms/settings")
        {
            Content = JsonContent.Create(new UpdateSmsSettingsDto(
                ProviderName: "SmsIr",
                IsEnabled: true,
                ApiKey: "sms-ir-real-secret-key-abcdef123456",
                LineNumber: "30007732",
                BaseUrl: "https://api.sms.ir/v1",
                TimeoutSeconds: 20,
                IsSandbox: true,
                DailyLimit: 2500,
                OtpCooldownSeconds: 60))
        };
        updateReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var updateResp = await _client.SendAsync(updateReq);
        updateResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var updated = (await updateResp.Content.ReadFromJsonAsync<ApiResponse<SmsSettingsDto>>())!.Data!;

        updated.IsEnabled.Should().BeTrue();
        updated.IsSandbox.Should().BeTrue();
        updated.DailyLimit.Should().Be(2500);
        updated.ApiKeyMasked.Should().NotBeNull();
        updated.ApiKeyMasked.Should().Contain("••••••••");
        updated.ApiKeyMasked.Should().NotBe("sms-ir-real-secret-key-abcdef123456");

        // 3. PUT settings again without providing API Key -> previous key must be preserved!
        var updateKeepKeyReq = new HttpRequestMessage(HttpMethod.Put, "/api/v1/admin/sms/settings")
        {
            Content = JsonContent.Create(new UpdateSmsSettingsDto(
                ProviderName: "SmsIr",
                IsEnabled: true,
                ApiKey: null, // Empty or null -> keep existing
                LineNumber: "30007732",
                BaseUrl: "https://api.sms.ir/v1",
                TimeoutSeconds: 25,
                IsSandbox: true,
                DailyLimit: 3000,
                OtpCooldownSeconds: 60))
        };
        updateKeepKeyReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var updateKeepKeyResp = await _client.SendAsync(updateKeepKeyReq);
        updateKeepKeyResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var preservedSettings = (await updateKeepKeyResp.Content.ReadFromJsonAsync<ApiResponse<SmsSettingsDto>>())!.Data!;

        preservedSettings.IsConfigured.Should().BeTrue();
        preservedSettings.ApiKeyMasked.Should().NotBeNull();
        preservedSettings.DailyLimit.Should().Be(3000);
    }

    [Fact]
    public async Task AdminSms_TestConnection_And_SendTest_ShouldSucceed()
    {
        var token = await GetAdminTokenAsync();

        // 1. Ensure sandbox mode is enabled for safe testing
        var updateReq = new HttpRequestMessage(HttpMethod.Put, "/api/v1/admin/sms/settings")
        {
            Content = JsonContent.Create(new UpdateSmsSettingsDto(
                ProviderName: "SmsIr",
                IsEnabled: true,
                ApiKey: "test-api-key-12345",
                LineNumber: "30007732",
                BaseUrl: "https://api.sms.ir/v1",
                TimeoutSeconds: 15,
                IsSandbox: true,
                DailyLimit: 1000,
                OtpCooldownSeconds: 60))
        };
        updateReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        await _client.SendAsync(updateReq);

        // 2. Test Connection
        var testConnReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/sms/test-connection");
        testConnReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var testConnResp = await _client.SendAsync(testConnReq);
        testConnResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var health = (await testConnResp.Content.ReadFromJsonAsync<ApiResponse<SmsProviderHealthResult>>())!.Data!;
        health.IsHealthy.Should().BeTrue();

        // 3. Send Test SMS
        var sendTestReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/sms/send-test")
        {
            Content = JsonContent.Create(new SendTestSmsRequestDto("09120001122", "پیامک تستی"))
        };
        sendTestReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var sendTestResp = await _client.SendAsync(sendTestReq);
        sendTestResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var sendResult = (await sendTestResp.Content.ReadFromJsonAsync<ApiResponse<SmsSendResult>>())!.Data!;
        sendResult.IsSuccess.Should().BeTrue();
        sendResult.MessageId.Should().NotBeNullOrWhiteSpace();

        // 4. Check Overview
        var overviewReq = new HttpRequestMessage(HttpMethod.Get, "/api/v1/admin/sms/overview");
        overviewReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var overviewResp = await _client.SendAsync(overviewReq);
        overviewResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var overview = (await overviewResp.Content.ReadFromJsonAsync<ApiResponse<SmsOverviewDto>>())!.Data!;
        overview.IsServiceEnabled.Should().BeTrue();
        overview.ActiveProvider.Should().Be("SmsIr");
        overview.RecentLogs.Should().NotBeEmpty();
    }

    [Fact]
    public async Task CustomerOtp_SendOtp_ShouldDispatchSmsAndRespectRateLimit()
    {
        var testMobile = "09128887766";

        // 1. First OTP request -> Should succeed
        var otpReq1 = await _client.PostAsJsonAsync("/api/v1/auth/send-otp", new SendOtpRequestDto(testMobile));
        otpReq1.StatusCode.Should().Be(HttpStatusCode.OK);
        var resp1 = (await otpReq1.Content.ReadFromJsonAsync<ApiResponse<SendOtpResponseDto>>())!.Data!;
        resp1.PhoneNumber.Should().Be(testMobile);

        // 2. Immediate second OTP request -> Must be rate limited!
        var otpReq2 = await _client.PostAsJsonAsync("/api/v1/auth/send-otp", new SendOtpRequestDto(testMobile));
        otpReq2.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var problem = await otpReq2.Content.ReadFromJsonAsync<Microsoft.AspNetCore.Mvc.ProblemDetails>();
        problem!.Title.Should().Be("Otp.TooManyRequests");
    }
}

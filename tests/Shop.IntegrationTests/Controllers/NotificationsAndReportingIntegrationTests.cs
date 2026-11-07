using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using Shop.Api.Common;
using Shop.Api.Controllers.Admin;
using Shop.Application.Common;
using Shop.Application.Modules.Identity;
using Shop.Application.Modules.Reports;
using Xunit;

namespace Shop.IntegrationTests.Controllers;

public class NotificationsAndReportingIntegrationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public NotificationsAndReportingIntegrationTests(CustomWebApplicationFactory factory)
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
    public async Task AdminNotifications_TemplateCrud_And_TestNotificationDispatch_ShouldSucceed()
    {
        var adminToken = await GetAdminTokenAsync();
        var suffix = Guid.NewGuid().ToString("N")[..6];

        // 1. List existing templates
        var listReq = new HttpRequestMessage(HttpMethod.Get, "/api/v1/admin/notifications/templates");
        listReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var listResp = await _client.SendAsync(listReq);
        listResp.StatusCode.Should().Be(HttpStatusCode.OK);

        // 2. Create custom template
        var notifType = $"OrderShipped_{suffix}";
        var createReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/notifications/templates")
        {
            Content = JsonContent.Create(new CreateNotificationTemplateRequestDto(
                Type: notifType,
                Channel: "Sms",
                SubjectTemplate: null,
                BodyTemplate: "سفارش {OrderNumber} با کد رهگیری {TrackingNumber} تحویل پست گردید.",
                Language: "fa",
                IsActive: true))
        };
        createReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var createResp = await _client.SendAsync(createReq);
        createResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var createdTemplate = (await createResp.Content.ReadFromJsonAsync<ApiResponse<NotificationTemplateDto>>())!.Data!;
        createdTemplate.Type.Should().Be(notifType);
        createdTemplate.Channel.Should().Be("Sms");

        // 3. Update template
        var updateReq = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/admin/notifications/templates/{createdTemplate.Id}")
        {
            Content = JsonContent.Create(new UpdateNotificationTemplateRequestDto(
                SubjectTemplate: null,
                BodyTemplate: "مشتری عزیز، سفارش {OrderNumber} با کد {TrackingNumber} ارسال شد.",
                Language: "fa",
                IsActive: true))
        };
        updateReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var updateResp = await _client.SendAsync(updateReq);
        updateResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var updatedTemplate = (await updateResp.Content.ReadFromJsonAsync<ApiResponse<NotificationTemplateDto>>())!.Data!;
        updatedTemplate.BodyTemplate.Should().Contain("مشتری عزیز");

        // 4. Test send notification
        var testReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/notifications/test")
        {
            Content = JsonContent.Create(new TestNotificationRequestDto(
                Channel: "Sms",
                Recipient: "09121112233",
                NotificationType: notifType,
                Tokens: new Dictionary<string, string>
                {
                    ["OrderNumber"] = "ORD-777",
                    ["TrackingNumber"] = "TRK-888"
                },
                Language: "fa"))
        };
        testReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var testResp = await _client.SendAsync(testReq);
        testResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var testSuccess = (await testResp.Content.ReadFromJsonAsync<ApiResponse<bool>>())!.Data;
        testSuccess.Should().BeTrue();

        // 5. Query audit logs -> should contain dispatched log
        var logsReq = new HttpRequestMessage(HttpMethod.Get, "/api/v1/admin/notifications/logs?pageNumber=1&pageSize=10");
        logsReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var logsResp = await _client.SendAsync(logsReq);
        logsResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var pagedLogs = (await logsResp.Content.ReadFromJsonAsync<ApiResponse<PagedList<NotificationLogDto>>>())!.Data!;
        pagedLogs.Items.Should().Contain(l => l.Recipient == "09121112233" && l.NotificationType == notifType);
    }

    [Fact]
    public async Task AdminReports_AllEndpoints_ShouldReturnComprehensiveData()
    {
        var adminToken = await GetAdminTokenAsync();

        // 1. Sales Report
        var salesReq = new HttpRequestMessage(HttpMethod.Get, "/api/v1/admin/reports/sales?interval=day");
        salesReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var salesResp = await _client.SendAsync(salesReq);
        salesResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var salesData = (await salesResp.Content.ReadFromJsonAsync<ApiResponse<SalesReportDto>>())!.Data!;
        salesData.Should().NotBeNull();
        salesData.TotalGrossRevenue.Should().BeGreaterThanOrEqualTo(0m);

        // 2. Orders Report
        var ordersReq = new HttpRequestMessage(HttpMethod.Get, "/api/v1/admin/reports/orders");
        ordersReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var ordersResp = await _client.SendAsync(ordersReq);
        ordersResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var ordersData = (await ordersResp.Content.ReadFromJsonAsync<ApiResponse<OrderReportDto>>())!.Data!;
        ordersData.Should().NotBeNull();

        // 3. Products Performance Report
        var productsReq = new HttpRequestMessage(HttpMethod.Get, "/api/v1/admin/reports/products?top=5");
        productsReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var productsResp = await _client.SendAsync(productsReq);
        productsResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var productsData = (await productsResp.Content.ReadFromJsonAsync<ApiResponse<ProductPerformanceReportDto>>())!.Data!;
        productsData.Should().NotBeNull();

        // 4. Inventory Report
        var invReq = new HttpRequestMessage(HttpMethod.Get, "/api/v1/admin/reports/inventory");
        invReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var invResp = await _client.SendAsync(invReq);
        invResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var invData = (await invResp.Content.ReadFromJsonAsync<ApiResponse<InventoryReportDto>>())!.Data!;
        invData.Should().NotBeNull();

        // 5. Customers Report
        var custReq = new HttpRequestMessage(HttpMethod.Get, "/api/v1/admin/reports/customers");
        custReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var custResp = await _client.SendAsync(custReq);
        custResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var custData = (await custResp.Content.ReadFromJsonAsync<ApiResponse<CustomerReportDto>>())!.Data!;
        custData.Should().NotBeNull();

        // 6. Financial Summary
        var finReq = new HttpRequestMessage(HttpMethod.Get, "/api/v1/admin/reports/financial");
        finReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var finResp = await _client.SendAsync(finReq);
        finResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var finData = (await finResp.Content.ReadFromJsonAsync<ApiResponse<FinancialSummaryDto>>())!.Data!;
        finData.Should().NotBeNull();

        // 7. Enqueue Export
        var exportReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/reports/export")
        {
            Content = JsonContent.Create(new EnqueueExportRequestDto("Sales", "CSV"))
        };
        exportReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var exportResp = await _client.SendAsync(exportReq);
        exportResp.StatusCode.Should().Be(HttpStatusCode.Accepted);
        var exportStatus = (await exportResp.Content.ReadFromJsonAsync<ApiResponse<ReportExportStatusDto>>())!.Data!;
        exportStatus.ExportId.Should().NotBeEmpty();

        // 8. Download Export
        var dlReq = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/admin/reports/exports/{exportStatus.ExportId}/download");
        dlReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var dlResp = await _client.SendAsync(dlReq);
        dlResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var csvBytes = await dlResp.Content.ReadAsByteArrayAsync();
        csvBytes.Length.Should().BeGreaterThan(0);
    }
}

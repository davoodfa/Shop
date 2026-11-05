using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using Shop.Api.Common;
using Shop.Application.Common;
using Shop.Application.Modules.Catalog;
using Shop.Application.Modules.Identity;
using Shop.Application.Modules.Inventory;
using Shop.Domain.Modules.Inventory;
using Xunit;

namespace Shop.IntegrationTests.Controllers;

public class InventoryEndpointsTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public InventoryEndpointsTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    private async Task<string> GetAdminTokenAsync()
    {
        var loginResponse = await _client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequestDto("admin@shop.local", "Admin@123456"));
        var loginResult = await loginResponse.Content.ReadFromJsonAsync<ApiResponse<AuthResponseDto>>();
        return loginResult!.Data!.AccessToken;
    }

    private async Task<(Guid ProductId, Guid VariantId)> CreateTestProductAndVariantAsync(string suffix, decimal price = 100m)
    {
        var adminToken = await GetAdminTokenAsync();

        var prodReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/products")
        {
            Content = JsonContent.Create(new CreateProductRequestDto($"Product {suffix}", $"prod-inv-{suffix}", price))
        };
        prodReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var prodResp = await _client.SendAsync(prodReq);
        var product = (await prodResp.Content.ReadFromJsonAsync<ApiResponse<ProductDetailDto>>())!.Data!;

        var sku = $"INV-{suffix}".ToUpperInvariant();
        var varReq = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/products/{product.Id}/variants")
        {
            Content = JsonContent.Create(new CreateVariantRequestDto(sku, price))
        };
        varReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var varResp = await _client.SendAsync(varReq);
        varResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var variant = (await varResp.Content.ReadFromJsonAsync<ApiResponse<ProductVariantDto>>())!.Data!;

        return (product.Id, variant.Id);
    }

    [Fact]
    public async Task Warehouse_Crud_Lifecycle_ShouldSucceed()
    {
        var adminToken = await GetAdminTokenAsync();
        var suffix = Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();

        // 1. Create Warehouse
        var createReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/inventory/warehouses")
        {
            Content = JsonContent.Create(new CreateWarehouseRequestDto($"WH-{suffix}", $"Warehouse {suffix}", "123 Logistic St", IsDefault: false))
        };
        createReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var createResp = await _client.SendAsync(createReq);
        createResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var warehouse = (await createResp.Content.ReadFromJsonAsync<ApiResponse<WarehouseDto>>())!.Data!;

        // 2. Duplicate code -> 409 Conflict
        var dupReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/inventory/warehouses")
        {
            Content = JsonContent.Create(new CreateWarehouseRequestDto($"WH-{suffix}", "Dup WH"))
        };
        dupReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var dupResp = await _client.SendAsync(dupReq);
        dupResp.StatusCode.Should().Be(HttpStatusCode.Conflict);

        // 3. Delete Warehouse
        var delReq = new HttpRequestMessage(HttpMethod.Delete, $"/api/v1/admin/inventory/warehouses/{warehouse.Id}");
        delReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var delResp = await _client.SendAsync(delReq);
        delResp.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Stock_Receiving_And_Adjustment_ShouldWriteToLedger()
    {
        var adminToken = await GetAdminTokenAsync();
        var suffix = Guid.NewGuid().ToString("N")[..6].ToLowerInvariant();
        var (_, variantId) = await CreateTestProductAndVariantAsync(suffix);

        // 1. Receive Stock (50 units)
        var receiveReq = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/inventory/stock/{variantId}/receive")
        {
            Content = JsonContent.Create(new StockReceiveRequestDto(50, "Initial batch purchase"))
        };
        receiveReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var receiveResp = await _client.SendAsync(receiveReq);
        receiveResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var stockItem = (await receiveResp.Content.ReadFromJsonAsync<ApiResponse<StockItemDto>>())!.Data!;
        stockItem.QuantityOnHand.Should().Be(50);
        stockItem.QuantityAvailable.Should().Be(50);

        // 2. Adjust Stock (to 45 units due to damage)
        var adjustReq = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/inventory/stock/items/{stockItem.Id}/adjust")
        {
            Content = JsonContent.Create(new StockAdjustmentRequestDto(45, "Damaged 5 units during inspection"))
        };
        adjustReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var adjustResp = await _client.SendAsync(adjustReq);
        adjustResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var adjustedStock = (await adjustResp.Content.ReadFromJsonAsync<ApiResponse<StockItemDto>>())!.Data!;
        adjustedStock.QuantityOnHand.Should().Be(45);
        adjustedStock.QuantityAvailable.Should().Be(45);

        // 3. Verify Stock Ledger has recorded both events
        var ledgerReq = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/admin/inventory/ledger?productVariantId={variantId}");
        ledgerReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var ledgerResp = await _client.SendAsync(ledgerReq);
        ledgerResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var ledgerResult = (await ledgerResp.Content.ReadFromJsonAsync<ApiResponse<PagedList<StockLedgerEntryDto>>>())!.Data!;

        ledgerResult.Items.Should().HaveCount(2);
        ledgerResult.Items.Should().Contain(l => l.EntryType == StockLedgerEntryType.PurchaseReceipt && l.QuantityChange == 50);
        ledgerResult.Items.Should().Contain(l => l.EntryType == StockLedgerEntryType.PhysicalAdjustment && l.QuantityChange == -5);
    }

    [Fact]
    public async Task Concurrent_Reservation_ShouldPreventOverselling()
    {
        var adminToken = await GetAdminTokenAsync();
        var suffix = Guid.NewGuid().ToString("N")[..6].ToLowerInvariant();
        var (_, variantId) = await CreateTestProductAndVariantAsync(suffix);

        // 1. Receive exactly 5 units of stock
        var receiveReq = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/inventory/stock/{variantId}/receive")
        {
            Content = JsonContent.Create(new StockReceiveRequestDto(5, "Limited stock batch"))
        };
        receiveReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var receiveResp = await _client.SendAsync(receiveReq);
        receiveResp.StatusCode.Should().Be(HttpStatusCode.OK);

        // 2. Fire 15 concurrent reservation requests for 1 unit each
        const int concurrentRequests = 15;
        var tasks = new Task<HttpResponseMessage>[concurrentRequests];

        for (int i = 0; i < concurrentRequests; i++)
        {
            var cartId = $"cart_{Guid.NewGuid():N}";
            tasks[i] = _client.PostAsJsonAsync("/api/v1/storefront/inventory/reservations", new StockReservationRequestDto(
                ProductVariantId: variantId,
                Quantity: 1,
                ReferenceType: "Cart",
                ReferenceId: cartId,
                ExpiryMinutes: 10));
        }

        var responses = await Task.WhenAll(tasks);

        var successCount = responses.Count(r => r.StatusCode == HttpStatusCode.OK);
        var failureCount = responses.Count(r => r.StatusCode == HttpStatusCode.BadRequest);

        // EXACTLY 5 MUST SUCCEED AND EXACTLY 10 MUST BE REJECTED!
        successCount.Should().Be(5);
        failureCount.Should().Be(10);

        // 3. Verify stock availability: TotalAvailable is now 0 (zero overselling!)
        var availResp = await _client.GetAsync($"/api/v1/storefront/inventory/{variantId}/availability");
        availResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var availResult = (await availResp.Content.ReadFromJsonAsync<ApiResponse<StockSummaryDto>>())!.Data!;

        availResult.TotalOnHand.Should().Be(5);
        availResult.TotalReserved.Should().Be(5);
        availResult.TotalAvailable.Should().Be(0);
    }

    [Fact]
    public async Task Stock_Reservation_And_Commit_Lifecycle_ShouldMaintainAccuracy()
    {
        var adminToken = await GetAdminTokenAsync();
        var suffix = Guid.NewGuid().ToString("N")[..6].ToLowerInvariant();
        var (_, variantId) = await CreateTestProductAndVariantAsync(suffix);

        // 1. Receive 10 units
        var receiveReq = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/inventory/stock/{variantId}/receive")
        {
            Content = JsonContent.Create(new StockReceiveRequestDto(10, "Stock for lifecycle"))
        };
        receiveReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        await _client.SendAsync(receiveReq);

        // 2. Reserve 3 units
        var resResp = await _client.PostAsJsonAsync("/api/v1/storefront/inventory/reservations", new StockReservationRequestDto(
            ProductVariantId: variantId,
            Quantity: 3,
            ReferenceType: "Checkout",
            ReferenceId: "CHK-001",
            ExpiryMinutes: 15));
        resResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var reservation = (await resResp.Content.ReadFromJsonAsync<ApiResponse<StockReservationDto>>())!.Data!;

        // Check availability
        var avail1 = (await (await _client.GetAsync($"/api/v1/storefront/inventory/{variantId}/availability")).Content.ReadFromJsonAsync<ApiResponse<StockSummaryDto>>())!.Data!;
        avail1.TotalOnHand.Should().Be(10);
        avail1.TotalReserved.Should().Be(3);
        avail1.TotalAvailable.Should().Be(7);

        // 3. Release 1 reservation by deleting it
        var delResp = await _client.DeleteAsync($"/api/v1/storefront/inventory/reservations/{reservation.Id}");
        delResp.StatusCode.Should().Be(HttpStatusCode.OK);

        // Availability restored
        var avail2 = (await (await _client.GetAsync($"/api/v1/storefront/inventory/{variantId}/availability")).Content.ReadFromJsonAsync<ApiResponse<StockSummaryDto>>())!.Data!;
        avail2.TotalOnHand.Should().Be(10);
        avail2.TotalReserved.Should().Be(0);
        avail2.TotalAvailable.Should().Be(10);
    }
}

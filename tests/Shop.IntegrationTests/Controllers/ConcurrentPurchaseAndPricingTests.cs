using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using Shop.Api.Common;
using Shop.Application.Common;
using Shop.Application.Modules.Cart;
using Shop.Application.Modules.Catalog;
using Shop.Application.Modules.Checkout;
using Shop.Application.Modules.Identity;
using Shop.Application.Modules.Inventory;
using Shop.Application.Modules.Orders;
using Shop.Application.Modules.Payments;
using Shop.Application.Modules.Shipping;
using Shop.Domain.Modules.Inventory;
using Shop.Domain.Modules.Orders;
using Xunit;

namespace Shop.IntegrationTests.Controllers;

public class ConcurrentPurchaseAndPricingTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public ConcurrentPurchaseAndPricingTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    private async Task<string> GetAdminTokenAsync()
    {
        var loginResponse = await _client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequestDto("admin@shop.local", "Admin@123456"));
        var loginResult = await loginResponse.Content.ReadFromJsonAsync<ApiResponse<AuthResponseDto>>();
        return loginResult!.Data!.AccessToken;
    }

    private async Task<(Guid ProductId, Guid VariantId, string Sku)> CreateProductWithStockAsync(string suffix, int initialStock, decimal price = 50000m)
    {
        var adminToken = await GetAdminTokenAsync();

        // 1. Create Product
        var prodReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/products")
        {
            Content = JsonContent.Create(new CreateProductRequestDto($"Persian Saffron {suffix}", $"saffron-{suffix}", price))
        };
        prodReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var prodResp = await _client.SendAsync(prodReq);
        var product = (await prodResp.Content.ReadFromJsonAsync<ApiResponse<ProductDetailDto>>())!.Data!;

        // 2. Create Variant
        var sku = $"SAF-{suffix}".ToUpperInvariant();
        var varReq = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/products/{product.Id}/variants")
        {
            Content = JsonContent.Create(new CreateVariantRequestDto(sku, price))
        };
        varReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var varResp = await _client.SendAsync(varReq);
        varResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var variant = (await varResp.Content.ReadFromJsonAsync<ApiResponse<ProductVariantDto>>())!.Data!;

        // 3. Receive Stock
        if (initialStock > 0)
        {
            var recReq = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/inventory/stock/{variant.Id}/receive")
            {
                Content = JsonContent.Create(new StockReceiveRequestDto(initialStock, "Initial stock for concurrency test"))
            };
            recReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
            var recResp = await _client.SendAsync(recReq);
            recResp.StatusCode.Should().Be(HttpStatusCode.OK);
        }

        return (product.Id, variant.Id, sku);
    }

    [Fact]
    public async Task Concurrent_Shoppers_Competing_For_Last_Three_Items_ShouldNeverOversell()
    {
        var suffix = Guid.NewGuid().ToString("N")[..6];
        const int initialStock = 3;
        const int concurrentShoppers = 12;

        var (_, variantId, _) = await CreateProductWithStockAsync(suffix, initialStock);

        // Verify initial stock
        var initialStockResp = await _client.GetAsync($"/api/v1/storefront/inventory/{variantId}/availability");
        var initialStockData = (await initialStockResp.Content.ReadFromJsonAsync<ApiResponse<StockSummaryDto>>())!.Data!;
        initialStockData.TotalAvailable.Should().Be(initialStock);

        // Fire 12 parallel requests competing for 1 unit each
        var tasks = new Task<HttpResponseMessage>[concurrentShoppers];
        for (var i = 0; i < concurrentShoppers; i++)
        {
            var cartRef = $"cart_{Guid.NewGuid():N}";
            tasks[i] = _client.PostAsJsonAsync("/api/v1/storefront/inventory/reservations", new StockReservationRequestDto(
                ProductVariantId: variantId,
                Quantity: 1,
                ReferenceType: "Cart",
                ReferenceId: cartRef,
                ExpiryMinutes: 10));
        }

        var responses = await Task.WhenAll(tasks);

        var successCount = responses.Count(r => r.StatusCode == HttpStatusCode.OK);
        var failureCount = responses.Count(r => r.StatusCode == HttpStatusCode.BadRequest);

        // STRICT INVARIANT: Exactly 3 succeed, exactly 9 rejected
        successCount.Should().Be(initialStock);
        failureCount.Should().Be(concurrentShoppers - initialStock);

        // Stock available MUST be strictly 0, never negative
        var finalStockResp = await _client.GetAsync($"/api/v1/storefront/inventory/{variantId}/availability");
        var finalStockData = (await finalStockResp.Content.ReadFromJsonAsync<ApiResponse<StockSummaryDto>>())!.Data!;
        finalStockData.TotalOnHand.Should().Be(initialStock);
        finalStockData.TotalReserved.Should().Be(initialStock);
        finalStockData.TotalAvailable.Should().Be(0);
    }

    [Fact]
    public async Task Order_Cancellation_Should_Immediately_Release_Stock_Reservations()
    {
        var suffix = Guid.NewGuid().ToString("N")[..6];
        var (_, variantId, _) = await CreateProductWithStockAsync(suffix, 10);

        // 1. Create a customer and login
        var email = $"payer_{suffix}@shop.local";
        var regResp = await _client.PostAsJsonAsync("/api/v1/auth/register", new RegisterRequestDto(email, "Password123!", "Ali", "Rezai", null));
        var authData = (await regResp.Content.ReadFromJsonAsync<ApiResponse<AuthResponseDto>>())!.Data!;

        // 2. Add to Cart
        var addCartReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/storefront/cart/items")
        {
            Content = JsonContent.Create(new AddItemToCartRequestDto(variantId, Quantity: 4))
        };
        addCartReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", authData.AccessToken);
        var addCartResp = await _client.SendAsync(addCartReq);
        addCartResp.StatusCode.Should().Be(HttpStatusCode.OK);

        // 3. Place Order (reserves 4 units in inventory)
        var shipResp = await _client.GetAsync("/api/v1/storefront/shipping-methods");
        var shippingMethods = (await shipResp.Content.ReadFromJsonAsync<ApiResponse<IReadOnlyList<ShippingMethodDto>>>())!.Data!;
        var shippingMethodId = shippingMethods.First().Id;

        var shippingAddress = new AddressDto("Ali Rezai", "Valiasr St", "Tehran", "1234567890", "Iran", "09120000000");
        var checkoutReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/storefront/checkout/order")
        {
            Content = JsonContent.Create(new CreateOrderRequestDto(
                GuestId: null,
                CustomerEmail: email,
                CustomerPhone: "09120000000",
                ShippingAddress: shippingAddress,
                BillingAddress: shippingAddress,
                ShippingMethodId: shippingMethodId,
                Notes: "Urgent delivery",
                IdempotencyKey: $"idem-{suffix}"))
        };
        checkoutReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", authData.AccessToken);
        var checkoutResp = await _client.SendAsync(checkoutReq);
        checkoutResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var order = (await checkoutResp.Content.ReadFromJsonAsync<ApiResponse<OrderConfirmationDto>>())!.Data!;

        // Check availability: 10 - 4 = 6 available
        var availAfterPlace = (await (await _client.GetAsync($"/api/v1/storefront/inventory/{variantId}/availability")).Content.ReadFromJsonAsync<ApiResponse<StockSummaryDto>>())!.Data!;
        availAfterPlace.TotalAvailable.Should().Be(6);
        availAfterPlace.TotalReserved.Should().Be(4);

        // 4. Cancel the Order
        var cancelReq = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/storefront/orders/{order.OrderId}/cancel")
        {
            Content = JsonContent.Create(new CancelOrderRequestDto("Changed mind"))
        };
        cancelReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", authData.AccessToken);
        var cancelResp = await _client.SendAsync(cancelReq);
        cancelResp.StatusCode.Should().Be(HttpStatusCode.OK);

        // 5. Verify that Stock Reservations were IMMEDIATELY released on order cancellation!
        var availAfterCancel = (await (await _client.GetAsync($"/api/v1/storefront/inventory/{variantId}/availability")).Content.ReadFromJsonAsync<ApiResponse<StockSummaryDto>>())!.Data!;
        availAfterCancel.TotalAvailable.Should().Be(10); // Restored to full 10!
        availAfterCancel.TotalReserved.Should().Be(0);
    }

    [Fact]
    public async Task Stock_Ledger_Maintains_Complete_Audit_Trail_For_Every_Inventory_Action()
    {
        var adminToken = await GetAdminTokenAsync();
        var suffix = Guid.NewGuid().ToString("N")[..6];
        var (_, variantId, sku) = await CreateProductWithStockAsync(suffix, 0);

        // 1. Receive 100 units
        var recReq = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/inventory/stock/{variantId}/receive")
        {
            Content = JsonContent.Create(new StockReceiveRequestDto(100, "Initial batch invoice #901"))
        };
        recReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var recResp = await _client.SendAsync(recReq);
        var stockItem = (await recResp.Content.ReadFromJsonAsync<ApiResponse<StockItemDto>>())!.Data!;

        // 2. Adjust to 95 (loss/spoilage)
        var adjReq = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/inventory/stock/items/{stockItem.Id}/adjust")
        {
            Content = JsonContent.Create(new StockAdjustmentRequestDto(95, "5 spoiled units discarded"))
        };
        adjReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        await _client.SendAsync(adjReq);

        // 3. Reserve 20 units
        var resResp = await _client.PostAsJsonAsync("/api/v1/storefront/inventory/reservations", new StockReservationRequestDto(
            ProductVariantId: variantId,
            Quantity: 20,
            ReferenceType: "Order",
            ReferenceId: $"ORD-{suffix}",
            ExpiryMinutes: 15));
        var res = (await resResp.Content.ReadFromJsonAsync<ApiResponse<StockReservationDto>>())!.Data!;

        // 4. Release 20 units
        await _client.DeleteAsync($"/api/v1/storefront/inventory/reservations/{res.Id}");

        // 5. Query Audit Ledger
        var ledgerReq = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/admin/inventory/ledger?productVariantId={variantId}");
        ledgerReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var ledgerResp = await _client.SendAsync(ledgerReq);
        ledgerResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var ledgerResult = (await ledgerResp.Content.ReadFromJsonAsync<ApiResponse<PagedList<StockLedgerEntryDto>>>())!.Data!;

        ledgerResult.Items.Should().HaveCount(4);
        ledgerResult.Items.Should().Contain(l => l.EntryType == StockLedgerEntryType.PurchaseReceipt && l.QuantityChange == 100);
        ledgerResult.Items.Should().Contain(l => l.EntryType == StockLedgerEntryType.PhysicalAdjustment && l.QuantityChange == -5);
        ledgerResult.Items.Should().Contain(l => l.EntryType == StockLedgerEntryType.ReservationPlaced && l.QuantityReservedAfter == 20);
        ledgerResult.Items.Should().Contain(l => l.EntryType == StockLedgerEntryType.ReservationReleased && l.QuantityReservedAfter == 0);
    }
}

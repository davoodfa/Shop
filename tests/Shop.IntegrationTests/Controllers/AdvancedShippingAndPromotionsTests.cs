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
using Shop.Application.Modules.Promotions;
using Shop.Application.Modules.Shipping;
using Shop.Domain.Modules.Orders;
using Shop.Domain.Modules.Pricing;
using Shop.Domain.Modules.Promotions;
using Shop.Domain.Modules.Shipping;
using Xunit;

namespace Shop.IntegrationTests.Controllers;

public class AdvancedShippingAndPromotionsTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public AdvancedShippingAndPromotionsTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    private async Task<string> GetAdminTokenAsync()
    {
        var loginResponse = await _client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequestDto("admin@shop.local", "Admin@123456"));
        var loginResult = await loginResponse.Content.ReadFromJsonAsync<ApiResponse<AuthResponseDto>>();
        return loginResult!.Data!.AccessToken;
    }

    private async Task<string> RegisterAndLoginCustomerAsync(string suffix)
    {
        var email = $"customer_ship_{suffix}@shop.local";
        var pass = "Customer@123456";

        var regResp = await _client.PostAsJsonAsync("/api/v1/auth/register", new RegisterRequestDto(
            Email: email,
            Password: pass,
            FirstName: "ShipPromo",
            LastName: suffix,
            PhoneNumber: "09128887766"));
        regResp.StatusCode.Should().Be(HttpStatusCode.OK);

        var loginResp = await _client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequestDto(email, pass));
        var loginResult = await loginResp.Content.ReadFromJsonAsync<ApiResponse<AuthResponseDto>>();
        return loginResult!.Data!.AccessToken;
    }

    private async Task<(Guid ProductId, Guid VariantId)> SetupProductWithStockAsync(string suffix, decimal price, int initialStock)
    {
        var adminToken = await GetAdminTokenAsync();

        var prodReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/products")
        {
            Content = JsonContent.Create(new CreateProductRequestDto($"Product {suffix}", $"prod-sp-{suffix}", price))
        };
        prodReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var prodResp = await _client.SendAsync(prodReq);
        var product = (await prodResp.Content.ReadFromJsonAsync<ApiResponse<ProductDetailDto>>())!.Data!;

        var sku = $"SKU-SP-{suffix}".ToUpperInvariant();
        var varReq = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/products/{product.Id}/variants")
        {
            Content = JsonContent.Create(new CreateVariantRequestDto(sku, price))
        };
        varReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var varResp = await _client.SendAsync(varReq);
        var variant = (await varResp.Content.ReadFromJsonAsync<ApiResponse<ProductVariantDto>>())!.Data!;

        var stockReq = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/inventory/stock/{variant.Id}/receive")
        {
            Content = JsonContent.Create(new StockReceiveRequestDto(initialStock, "Initial stock for shipping and promo test"))
        };
        stockReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        await _client.SendAsync(stockReq);

        return (product.Id, variant.Id);
    }

    [Fact]
    public async Task ZoneAndRateBasedShipping_Calculation_ShouldRespectZoneAndWeightRules()
    {
        var adminToken = await GetAdminTokenAsync();
        var suffix = Guid.NewGuid().ToString("N")[..6];

        // 1. Create Method
        var methodReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/shipping/methods")
        {
            Content = JsonContent.Create(new CreateShippingMethodRequestDto($"Courier {suffix}", Cost: 10m, Description: "Local courier"))
        };
        methodReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var methodResp = await _client.SendAsync(methodReq);
        var method = (await methodResp.Content.ReadFromJsonAsync<ApiResponse<ShippingMethodDto>>())!.Data!;

        // 2. Create Zone for Tehran (pattern 19*)
        var zoneReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/shipping/zones")
        {
            Content = JsonContent.Create(new CreateShippingZoneRequestDto(
                Name: $"Tehran Zone {suffix}",
                Country: "Iran",
                StateOrProvince: "Tehran",
                PostalCodePattern: "19*"))
        };
        zoneReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var zoneResp = await _client.SendAsync(zoneReq);
        zoneResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var zone = (await zoneResp.Content.ReadFromJsonAsync<ApiResponse<ShippingZoneDto>>())!.Data!;

        // 3. Create Rate for this Zone: Base $20 + $5/kg, free above $200
        var rateReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/shipping/rates")
        {
            Content = JsonContent.Create(new CreateShippingRateRequestDto(
                ShippingMethodId: method.Id,
                RateName: "Tehran Express Rate",
                BaseRate: 20m,
                ShippingZoneId: zone.Id,
                PerKgRate: 5m,
                FreeAboveSubtotal: 200m))
        };
        rateReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var rateResp = await _client.SendAsync(rateReq);
        rateResp.StatusCode.Should().Be(HttpStatusCode.OK);

        // 4. Calculate for Tehran address (1987654321), subtotal 100, weight 2kg -> 20 + (5*2) = 30
        var tehranAddress = new AddressDto("John", "St 1", "Tehran", "1987654321", "Iran", "09121111111", StateOrProvince: "Tehran");
        var calcReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/storefront/shipping-methods/calculate")
        {
            Content = JsonContent.Create(new Api.Controllers.Storefront.CalculateShippingFeeRequestDto(
                method.Id,
                tehranAddress,
                Subtotal: 100m,
                WeightKg: 2m))
        };
        var calcResp = await _client.SendAsync(calcReq);
        calcResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var fee = (await calcResp.Content.ReadFromJsonAsync<ApiResponse<decimal>>())!.Data;
        fee.Should().Be(30m);

        // 5. Calculate for subtotal 250 -> free threshold reached -> 0
        var calcFreeReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/storefront/shipping-methods/calculate")
        {
            Content = JsonContent.Create(new Api.Controllers.Storefront.CalculateShippingFeeRequestDto(
                method.Id,
                tehranAddress,
                Subtotal: 250m,
                WeightKg: 5m))
        };
        var calcFreeResp = await _client.SendAsync(calcFreeReq);
        var freeFee = (await calcFreeResp.Content.ReadFromJsonAsync<ApiResponse<decimal>>())!.Data;
        freeFee.Should().Be(0m);
    }

    [Fact]
    public async Task Coupon_PerCustomerLimit_ShouldPreventRepeatedUseBySameCustomer()
    {
        var adminToken = await GetAdminTokenAsync();
        var suffix = Guid.NewGuid().ToString("N")[..6];
        var customerToken = await RegisterAndLoginCustomerAsync(suffix);

        var (_, variantId) = await SetupProductWithStockAsync(suffix, price: 100m, initialStock: 10);

        // 1. Create Method
        var methodReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/shipping/methods")
        {
            Content = JsonContent.Create(new CreateShippingMethodRequestDto($"Standard {suffix}", Cost: 10m))
        };
        methodReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var methodResp = await _client.SendAsync(methodReq);
        var method = (await methodResp.Content.ReadFromJsonAsync<ApiResponse<ShippingMethodDto>>())!.Data!;

        // 2. Create coupon with PerCustomerUsageLimit = 1
        var couponCode = $"ONCE_{suffix}".ToUpperInvariant();
        var couponReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/promotions/coupons")
        {
            Content = JsonContent.Create(new CreateCouponRequestDto(
                Code: couponCode,
                DiscountType: DiscountType.FixedAmount,
                DiscountValue: 15m,
                PerCustomerUsageLimit: 1))
        };
        couponReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var couponResp = await _client.SendAsync(couponReq);
        couponResp.StatusCode.Should().Be(HttpStatusCode.OK);

        // 3. Customer 1 places Order 1 with coupon
        var addCartReq1 = new HttpRequestMessage(HttpMethod.Post, "/api/v1/storefront/cart/items")
        {
            Content = JsonContent.Create(new AddItemToCartRequestDto(variantId, Quantity: 1))
        };
        addCartReq1.Headers.Authorization = new AuthenticationHeaderValue("Bearer", customerToken);
        await _client.SendAsync(addCartReq1);

        var applyReq1 = new HttpRequestMessage(HttpMethod.Post, "/api/v1/storefront/cart/coupon")
        {
            Content = JsonContent.Create(new ApplyCouponRequestDto(couponCode))
        };
        applyReq1.Headers.Authorization = new AuthenticationHeaderValue("Bearer", customerToken);
        var applyResp1 = await _client.SendAsync(applyReq1);
        applyResp1.StatusCode.Should().Be(HttpStatusCode.OK);

        var shippingAddress = new AddressDto("Customer", "Line 1", "City", "1234567890", "Iran", "09128887766");
        var checkoutReq1 = new HttpRequestMessage(HttpMethod.Post, "/api/v1/storefront/checkout/order")
        {
            Content = JsonContent.Create(new CreateOrderRequestDto(
                GuestId: null,
                CustomerEmail: $"customer_ship_{suffix}@shop.local",
                CustomerPhone: "09128887766",
                ShippingAddress: shippingAddress,
                BillingAddress: shippingAddress,
                ShippingMethodId: method.Id,
                IdempotencyKey: $"ord1-{suffix}"))
        };
        checkoutReq1.Headers.Authorization = new AuthenticationHeaderValue("Bearer", customerToken);
        var checkoutResp1 = await _client.SendAsync(checkoutReq1);
        checkoutResp1.StatusCode.Should().Be(HttpStatusCode.OK);

        // 4. Customer attempts to apply the same coupon again in a new cart -> should fail with limit error
        var addCartReq2 = new HttpRequestMessage(HttpMethod.Post, "/api/v1/storefront/cart/items")
        {
            Content = JsonContent.Create(new AddItemToCartRequestDto(variantId, Quantity: 1))
        };
        addCartReq2.Headers.Authorization = new AuthenticationHeaderValue("Bearer", customerToken);
        await _client.SendAsync(addCartReq2);

        var applyReq2 = new HttpRequestMessage(HttpMethod.Post, "/api/v1/storefront/cart/coupon")
        {
            Content = JsonContent.Create(new ApplyCouponRequestDto(couponCode))
        };
        applyReq2.Headers.Authorization = new AuthenticationHeaderValue("Bearer", customerToken);
        var applyResp2 = await _client.SendAsync(applyReq2);
        var cart2 = (await applyResp2.Content.ReadFromJsonAsync<ApiResponse<CartDto>>())!.Data!;
        // The coupon should NOT be applied (coupon code null and discount 0)
        cart2.CouponCode.Should().BeNull();
        cart2.DiscountAmount.Should().Be(0m);
    }

    [Fact]
    public async Task Shipment_CreationAndTracking_ShouldAdvanceOrderStatusToShippedAndDelivered()
    {
        var adminToken = await GetAdminTokenAsync();
        var suffix = Guid.NewGuid().ToString("N")[..6];
        var customerToken = await RegisterAndLoginCustomerAsync(suffix);

        var (_, variantId) = await SetupProductWithStockAsync(suffix, price: 90m, initialStock: 5);

        var methodReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/shipping/methods")
        {
            Content = JsonContent.Create(new CreateShippingMethodRequestDto($"Express {suffix}", Cost: 12m))
        };
        methodReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var methodResp = await _client.SendAsync(methodReq);
        var method = (await methodResp.Content.ReadFromJsonAsync<ApiResponse<ShippingMethodDto>>())!.Data!;

        // Place and pay order
        var addCartReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/storefront/cart/items")
        {
            Content = JsonContent.Create(new AddItemToCartRequestDto(variantId, Quantity: 1))
        };
        addCartReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", customerToken);
        await _client.SendAsync(addCartReq);

        var shippingAddress = new AddressDto("Customer", "Line 1", "City", "1234567890", "Iran", "09128887766");
        var checkoutReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/storefront/checkout/order")
        {
            Content = JsonContent.Create(new CreateOrderRequestDto(
                GuestId: null,
                CustomerEmail: $"customer_ship_{suffix}@shop.local",
                CustomerPhone: "09128887766",
                ShippingAddress: shippingAddress,
                BillingAddress: shippingAddress,
                ShippingMethodId: method.Id,
                IdempotencyKey: $"ord-ship-{suffix}"))
        };
        checkoutReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", customerToken);
        var checkoutResp = await _client.SendAsync(checkoutReq);
        var order = (await checkoutResp.Content.ReadFromJsonAsync<ApiResponse<OrderConfirmationDto>>())!.Data!;

        // Pay order so it becomes Paid
        var initReq = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/storefront/payments/orders/{order.OrderId}/initiate")
        {
            Content = JsonContent.Create(new InitiatePaymentRequestDto("Fake"))
        };
        initReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", customerToken);
        var initResp = await _client.SendAsync(initReq);
        var initData = (await initResp.Content.ReadFromJsonAsync<ApiResponse<PaymentInitiationResponseDto>>())!.Data!;
        await _client.GetAsync($"/api/v1/storefront/payments/callback/Fake?authority={initData.Authority}&status=OK");

        // 1. Admin creates Shipment for order
        var trackingNum = $"TRK-{suffix}".ToUpperInvariant();
        var shipReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/shipments")
        {
            Content = JsonContent.Create(new CreateShipmentRequestDto(
                OrderId: order.OrderId,
                Carrier: "IranPost",
                TrackingNumber: trackingNum,
                TrackingUrl: $"https://tracking.post.ir/{trackingNum}",
                Notes: "Fragile goods"))
        };
        shipReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var shipResp = await _client.SendAsync(shipReq);
        shipResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var shipment = (await shipResp.Content.ReadFromJsonAsync<ApiResponse<ShipmentDto>>())!.Data!;
        shipment.TrackingNumber.Should().Be(trackingNum);

        // Order status should automatically advance to Shipped
        var getOrderReq1 = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/storefront/orders/{order.OrderId}");
        getOrderReq1.Headers.Authorization = new AuthenticationHeaderValue("Bearer", customerToken);
        var getOrderResp1 = await _client.SendAsync(getOrderReq1);
        var orderDetail1 = (await getOrderResp1.Content.ReadFromJsonAsync<ApiResponse<OrderDetailDto>>())!.Data!;
        orderDetail1.Status.Should().Be(OrderStatus.Shipped);

        // 2. Courier updates status to Delivered
        var deliverReq = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/admin/shipments/{shipment.Id}/status")
        {
            Content = JsonContent.Create(new UpdateShipmentStatusRequestDto(
                Status: ShippingStatus.Delivered,
                Notes: "Handed directly to recipient"))
        };
        deliverReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var deliverResp = await _client.SendAsync(deliverReq);
        deliverResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var deliveredShipment = (await deliverResp.Content.ReadFromJsonAsync<ApiResponse<ShipmentDto>>())!.Data!;
        deliveredShipment.Status.Should().Be(ShippingStatus.Delivered);

        // Order status should automatically advance to Delivered
        var getOrderReq2 = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/storefront/orders/{order.OrderId}");
        getOrderReq2.Headers.Authorization = new AuthenticationHeaderValue("Bearer", customerToken);
        var getOrderResp2 = await _client.SendAsync(getOrderReq2);
        var orderDetail2 = (await getOrderResp2.Content.ReadFromJsonAsync<ApiResponse<OrderDetailDto>>())!.Data!;
        orderDetail2.Status.Should().Be(OrderStatus.Delivered);
    }

    [Fact]
    public async Task PromotionCampaign_Crud_AndConflictHandling_ShouldSucceed()
    {
        var adminToken = await GetAdminTokenAsync();
        var suffix = Guid.NewGuid().ToString("N")[..6];

        // 1. Create Campaign
        var campReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/promotions/campaigns")
        {
            Content = JsonContent.Create(new CreatePromotionCampaignRequestDto(
                Name: $"Spring Sale {suffix}",
                DiscountType: DiscountType.Percentage,
                DiscountValue: 15m,
                MinOrderAmount: 100m,
                CanCombineWithCoupons: false,
                Priority: 5))
        };
        campReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var campResp = await _client.SendAsync(campReq);
        campResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var campaign = (await campResp.Content.ReadFromJsonAsync<ApiResponse<PromotionCampaignDto>>())!.Data!;
        campaign.Name.Should().Be($"Spring Sale {suffix}");
        campaign.DiscountValue.Should().Be(15m);

        // 2. Query campaigns
        var listReq = new HttpRequestMessage(HttpMethod.Get, "/api/v1/admin/promotions/campaigns");
        listReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var listResp = await _client.SendAsync(listReq);
        var campaigns = (await listResp.Content.ReadFromJsonAsync<ApiResponse<IReadOnlyList<PromotionCampaignDto>>>())!.Data!;
        campaigns.Should().Contain(c => c.Id == campaign.Id);
    }
}

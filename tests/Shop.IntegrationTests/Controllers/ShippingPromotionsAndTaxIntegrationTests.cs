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
using Shop.Application.Modules.Pricing;
using Shop.Application.Modules.Promotions;
using Shop.Application.Modules.Shipping;
using Shop.Domain.Modules.Orders;
using Shop.Domain.Modules.Pricing;
using Shop.Domain.Modules.Promotions;
using Shop.Domain.Modules.Shipping;
using Xunit;

namespace Shop.IntegrationTests.Controllers;

public class ShippingPromotionsAndTaxIntegrationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public ShippingPromotionsAndTaxIntegrationTests(CustomWebApplicationFactory factory)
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
        var email = $"cust_p8_{suffix}@shop.local";
        var pass = "Customer@123456";

        var regResp = await _client.PostAsJsonAsync("/api/v1/auth/register", new RegisterRequestDto(
            Email: email,
            Password: pass,
            FirstName: "فاز",
            LastName: $"هشت_{suffix}",
            PhoneNumber: "09129998877"));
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
            Content = JsonContent.Create(new CreateProductRequestDto($"کالای آزمایشی {suffix}", $"prod-p8-{suffix}", price))
        };
        prodReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var prodResp = await _client.SendAsync(prodReq);
        prodResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var product = (await prodResp.Content.ReadFromJsonAsync<ApiResponse<ProductDetailDto>>())!.Data!;

        var sku = $"SKU8{Guid.NewGuid():N}"[..12].ToUpperInvariant();
        var varReq = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/products/{product.Id}/variants")
        {
            Content = JsonContent.Create(new CreateVariantRequestDto(sku, price))
        };
        varReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var varResp = await _client.SendAsync(varReq);
        varResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var variant = (await varResp.Content.ReadFromJsonAsync<ApiResponse<ProductVariantDto>>())!.Data!;

        var stockReq = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/inventory/stock/{variant.Id}/receive")
        {
            Content = JsonContent.Create(new StockReceiveRequestDto(initialStock, "Initial stock for phase 8 tests"))
        };
        stockReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var stockResp = await _client.SendAsync(stockReq);
        stockResp.StatusCode.Should().Be(HttpStatusCode.OK);

        return (product.Id, variant.Id);
    }

    [Fact]
    public async Task ShippingZone_TehranProvince_And_WeightCalculation_With_FreeAboveSubtotal_Threshold()
    {
        var adminToken = await GetAdminTokenAsync();
        var suffix = Guid.NewGuid().ToString("N")[..6].ToLowerInvariant();

        // 1. Create Base Shipping Method with default cost 15
        var methodReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/shipping/methods")
        {
            Content = JsonContent.Create(new CreateShippingMethodRequestDto($"ارسال اکسپرس {suffix}", Cost: 15m, Description: "پیک ویژه تهران"))
        };
        methodReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var methodResp = await _client.SendAsync(methodReq);
        methodResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var method = (await methodResp.Content.ReadFromJsonAsync<ApiResponse<ShippingMethodDto>>())!.Data!;

        // 2. Create Tehran Shipping Zone (Iran, Tehran, 19*)
        var zoneReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/shipping/zones")
        {
            Content = JsonContent.Create(new CreateShippingZoneRequestDto(
                Name: $"منطقه تهران {suffix}",
                Country: "ایران",
                StateOrProvince: "تهران",
                PostalCodePattern: "19*"))
        };
        zoneReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var zoneResp = await _client.SendAsync(zoneReq);
        zoneResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var zone = (await zoneResp.Content.ReadFromJsonAsync<ApiResponse<ShippingZoneDto>>())!.Data!;

        // 3. Create Zone Shipping Rate: Base 25 + 4 per kg, Free above 150
        var rateReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/shipping/rates")
        {
            Content = JsonContent.Create(new CreateShippingRateRequestDto(
                ShippingMethodId: method.Id,
                RateName: "نرخ وزنی تهران",
                BaseRate: 25m,
                ShippingZoneId: zone.Id,
                PerKgRate: 4m,
                FreeAboveSubtotal: 150m))
        };
        rateReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var rateResp = await _client.SendAsync(rateReq);
        rateResp.StatusCode.Should().Be(HttpStatusCode.OK);

        // 4. Case A: Tehran address, weight 3kg, subtotal 100 (< 150) -> Base (25) + 3*4 (12) = 37
        var tehranAddress = new AddressDto("سهراب سپهری", "خیابان شریعتی", "تهران", "1998765432", "ایران", "09121112233", StateOrProvince: "تهران");
        var calcReqA = new HttpRequestMessage(HttpMethod.Post, "/api/v1/storefront/shipping-methods/calculate")
        {
            Content = JsonContent.Create(new Api.Controllers.Storefront.CalculateShippingFeeRequestDto(
                method.Id,
                tehranAddress,
                Subtotal: 100m,
                WeightKg: 3m))
        };
        var calcRespA = await _client.SendAsync(calcReqA);
        calcRespA.StatusCode.Should().Be(HttpStatusCode.OK);
        var feeA = (await calcRespA.Content.ReadFromJsonAsync<ApiResponse<decimal>>())!.Data;
        feeA.Should().Be(37m);

        // 5. Case B: Tehran address, subtotal 160 (>= 150 free threshold) -> 0
        var calcReqB = new HttpRequestMessage(HttpMethod.Post, "/api/v1/storefront/shipping-methods/calculate")
        {
            Content = JsonContent.Create(new Api.Controllers.Storefront.CalculateShippingFeeRequestDto(
                method.Id,
                tehranAddress,
                Subtotal: 160m,
                WeightKg: 5m))
        };
        var calcRespB = await _client.SendAsync(calcReqB);
        var feeB = (await calcRespB.Content.ReadFromJsonAsync<ApiResponse<decimal>>())!.Data;
        feeB.Should().Be(0m);

        // 6. Case C: Address outside Tehran (e.g. Shiraz, postal code 7134567890) -> No rate matches -> Fallback to base method cost 15
        var shirazAddress = new AddressDto("حافظ شیرازی", "خیابان ارم", "شیراز", "7134567890", "ایران", "09171112233", StateOrProvince: "فارس");
        var calcReqC = new HttpRequestMessage(HttpMethod.Post, "/api/v1/storefront/shipping-methods/calculate")
        {
            Content = JsonContent.Create(new Api.Controllers.Storefront.CalculateShippingFeeRequestDto(
                method.Id,
                shirazAddress,
                Subtotal: 100m,
                WeightKg: 3m))
        };
        var calcRespC = await _client.SendAsync(calcReqC);
        var feeC = (await calcRespC.Content.ReadFromJsonAsync<ApiResponse<decimal>>())!.Data;
        feeC.Should().Be(15m);
    }

    [Fact]
    public async Task Coupon_PercentageWithMaxDiscountCap_And_MinOrderAmount_Enforcement()
    {
        var adminToken = await GetAdminTokenAsync();
        var suffix = Guid.NewGuid().ToString("N")[..6].ToLowerInvariant();
        var customerToken = await RegisterAndLoginCustomerAsync(suffix);

        var (_, variantSmallId) = await SetupProductWithStockAsync($"sm-{suffix}", price: 80m, initialStock: 10);
        var (_, variantLargeId) = await SetupProductWithStockAsync($"lg-{suffix}", price: 200m, initialStock: 10);

        // Create Coupon: 20% discount, MinOrderAmount = 100, MaxDiscountAmount = 30
        var couponCode = $"CAP20_{suffix}".ToUpperInvariant();
        var couponReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/promotions/coupons")
        {
            Content = JsonContent.Create(new CreateCouponRequestDto(
                Code: couponCode,
                DiscountType: DiscountType.Percentage,
                DiscountValue: 20m,
                MinOrderAmount: 100m,
                MaxDiscountAmount: 30m))
        };
        couponReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var couponResp = await _client.SendAsync(couponReq);
        couponResp.StatusCode.Should().Be(HttpStatusCode.OK);

        // 1. Add small item ($80 < $100 min order amount) to customer cart
        var addCart1 = new HttpRequestMessage(HttpMethod.Post, "/api/v1/storefront/cart/items")
        {
            Content = JsonContent.Create(new AddItemToCartRequestDto(variantSmallId, Quantity: 1))
        };
        addCart1.Headers.Authorization = new AuthenticationHeaderValue("Bearer", customerToken);
        await _client.SendAsync(addCart1);

        // Try applying coupon -> subtotal 80 is below 100 -> coupon should not apply
        var applyReq1 = new HttpRequestMessage(HttpMethod.Post, "/api/v1/storefront/cart/coupon")
        {
            Content = JsonContent.Create(new ApplyCouponRequestDto(couponCode))
        };
        applyReq1.Headers.Authorization = new AuthenticationHeaderValue("Bearer", customerToken);
        var applyResp1 = await _client.SendAsync(applyReq1);
        var cart1 = (await applyResp1.Content.ReadFromJsonAsync<ApiResponse<CartDto>>())!.Data!;
        cart1.CouponCode.Should().BeNull();
        cart1.DiscountAmount.Should().Be(0m);

        // 2. Add large item ($200) -> total subtotal = 280 (>= 100)
        var addCart2 = new HttpRequestMessage(HttpMethod.Post, "/api/v1/storefront/cart/items")
        {
            Content = JsonContent.Create(new AddItemToCartRequestDto(variantLargeId, Quantity: 1))
        };
        addCart2.Headers.Authorization = new AuthenticationHeaderValue("Bearer", customerToken);
        await _client.SendAsync(addCart2);

        // Now apply coupon -> 20% of 280 = 56, but capped at MaxDiscountAmount = 30
        var applyReq2 = new HttpRequestMessage(HttpMethod.Post, "/api/v1/storefront/cart/coupon")
        {
            Content = JsonContent.Create(new ApplyCouponRequestDto(couponCode))
        };
        applyReq2.Headers.Authorization = new AuthenticationHeaderValue("Bearer", customerToken);
        var applyResp2 = await _client.SendAsync(applyReq2);
        applyResp2.StatusCode.Should().Be(HttpStatusCode.OK);
        var cart2 = (await applyResp2.Content.ReadFromJsonAsync<ApiResponse<CartDto>>())!.Data!;
        cart2.CouponCode.Should().Be(couponCode);
        cart2.DiscountAmount.Should().Be(30m);
    }

    [Fact]
    public async Task Coupon_GlobalUsageLimit_Enforcement_ShouldRejectWhenExceeded()
    {
        var adminToken = await GetAdminTokenAsync();
        var suffix = Guid.NewGuid().ToString("N")[..6].ToLowerInvariant();
        var cust1Token = await RegisterAndLoginCustomerAsync($"c1_{suffix}");
        var cust2Token = await RegisterAndLoginCustomerAsync($"c2_{suffix}");

        var (_, variantId) = await SetupProductWithStockAsync(suffix, price: 100m, initialStock: 10);

        // Shipping method
        var methodReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/shipping/methods")
        {
            Content = JsonContent.Create(new CreateShippingMethodRequestDto($"ارسال عادی {suffix}", Cost: 10m))
        };
        methodReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var methodResp = await _client.SendAsync(methodReq);
        var method = (await methodResp.Content.ReadFromJsonAsync<ApiResponse<ShippingMethodDto>>())!.Data!;

        // Coupon with Global UsageLimit = 1
        var couponCode = $"LIMIT1_{suffix}".ToUpperInvariant();
        var couponReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/promotions/coupons")
        {
            Content = JsonContent.Create(new CreateCouponRequestDto(
                Code: couponCode,
                DiscountType: DiscountType.FixedAmount,
                DiscountValue: 20m,
                UsageLimit: 1))
        };
        couponReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var couponResp = await _client.SendAsync(couponReq);
        couponResp.StatusCode.Should().Be(HttpStatusCode.OK);

        // Customer 1 adds item, applies coupon, and places order
        var addCart1 = new HttpRequestMessage(HttpMethod.Post, "/api/v1/storefront/cart/items")
        {
            Content = JsonContent.Create(new AddItemToCartRequestDto(variantId, Quantity: 1))
        };
        addCart1.Headers.Authorization = new AuthenticationHeaderValue("Bearer", cust1Token);
        await _client.SendAsync(addCart1);

        var applyReq1 = new HttpRequestMessage(HttpMethod.Post, "/api/v1/storefront/cart/coupon")
        {
            Content = JsonContent.Create(new ApplyCouponRequestDto(couponCode))
        };
        applyReq1.Headers.Authorization = new AuthenticationHeaderValue("Bearer", cust1Token);
        var applyResp1 = await _client.SendAsync(applyReq1);
        var cart1 = (await applyResp1.Content.ReadFromJsonAsync<ApiResponse<CartDto>>())!.Data!;
        cart1.CouponCode.Should().Be(couponCode);
        cart1.DiscountAmount.Should().Be(20m);

        var address = new AddressDto("مشتری اول", "خیابان اول", "تهران", "1234567890", "ایران", "09129998877");
        var checkoutReq1 = new HttpRequestMessage(HttpMethod.Post, "/api/v1/storefront/checkout/order")
        {
            Content = JsonContent.Create(new CreateOrderRequestDto(
                GuestId: null,
                CustomerEmail: $"cust_p8_c1_{suffix}@shop.local",
                CustomerPhone: "09129998877",
                ShippingAddress: address,
                BillingAddress: address,
                ShippingMethodId: method.Id,
                IdempotencyKey: $"ord-lim1-{suffix}"))
        };
        checkoutReq1.Headers.Authorization = new AuthenticationHeaderValue("Bearer", cust1Token);
        var checkoutResp1 = await _client.SendAsync(checkoutReq1);
        checkoutResp1.StatusCode.Should().Be(HttpStatusCode.OK);

        // Now Customer 2 adds item and attempts to apply the same coupon -> should fail because TimesUsed >= UsageLimit
        var addCart2 = new HttpRequestMessage(HttpMethod.Post, "/api/v1/storefront/cart/items")
        {
            Content = JsonContent.Create(new AddItemToCartRequestDto(variantId, Quantity: 1))
        };
        addCart2.Headers.Authorization = new AuthenticationHeaderValue("Bearer", cust2Token);
        await _client.SendAsync(addCart2);

        var applyReq2 = new HttpRequestMessage(HttpMethod.Post, "/api/v1/storefront/cart/coupon")
        {
            Content = JsonContent.Create(new ApplyCouponRequestDto(couponCode))
        };
        applyReq2.Headers.Authorization = new AuthenticationHeaderValue("Bearer", cust2Token);
        var applyResp2 = await _client.SendAsync(applyReq2);
        var cart2 = (await applyResp2.Content.ReadFromJsonAsync<ApiResponse<CartDto>>())!.Data!;
        cart2.CouponCode.Should().BeNull();
        cart2.DiscountAmount.Should().Be(0m);
    }

    [Fact]
    public async Task Shipment_Creation_PopulatesCarrierAndTracking_InStorefrontOrderDetail()
    {
        var adminToken = await GetAdminTokenAsync();
        var suffix = Guid.NewGuid().ToString("N")[..6].ToLowerInvariant();
        var customerToken = await RegisterAndLoginCustomerAsync(suffix);

        var (_, variantId) = await SetupProductWithStockAsync(suffix, price: 120m, initialStock: 5);

        var methodReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/shipping/methods")
        {
            Content = JsonContent.Create(new CreateShippingMethodRequestDto($"ارسال سفارشی {suffix}", Cost: 18m))
        };
        methodReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var methodResp = await _client.SendAsync(methodReq);
        var method = (await methodResp.Content.ReadFromJsonAsync<ApiResponse<ShippingMethodDto>>())!.Data!;

        // Customer adds item and checks out
        var addCartReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/storefront/cart/items")
        {
            Content = JsonContent.Create(new AddItemToCartRequestDto(variantId, Quantity: 1))
        };
        addCartReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", customerToken);
        await _client.SendAsync(addCartReq);

        var address = new AddressDto("تحویل گیرنده", "خیابان ولیعصر", "تهران", "1939511111", "ایران", "09129998877");
        var checkoutReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/storefront/checkout/order")
        {
            Content = JsonContent.Create(new CreateOrderRequestDto(
                GuestId: null,
                CustomerEmail: $"cust_p8_{suffix}@shop.local",
                CustomerPhone: "09129998877",
                ShippingAddress: address,
                BillingAddress: address,
                ShippingMethodId: method.Id,
                IdempotencyKey: $"ord-trk-{suffix}"))
        };
        checkoutReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", customerToken);
        var checkoutResp = await _client.SendAsync(checkoutReq);
        checkoutResp.StatusCode.Should().Be(HttpStatusCode.OK);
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

        // Admin creates Shipment with Carrier and TrackingNumber
        var trackingNum = $"POST-{Guid.NewGuid():N}"[..14].ToUpperInvariant();
        var trackingUrl = $"https://tracking.post.ir/?id={trackingNum}";
        var shipReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/shipments")
        {
            Content = JsonContent.Create(new CreateShipmentRequestDto(
                OrderId: order.OrderId,
                Carrier: "شرکت ملی پست",
                TrackingNumber: trackingNum,
                TrackingUrl: trackingUrl,
                Notes: "بسته‌بندی ضربه‌گیر"))
        };
        shipReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var shipResp = await _client.SendAsync(shipReq);
        shipResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var shipment = (await shipResp.Content.ReadFromJsonAsync<ApiResponse<ShipmentDto>>())!.Data!;

        // Storefront order detail should now reflect Shipped status AND have ShippingCarrier, TrackingNumber, TrackingUrl
        var getOrderReq = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/storefront/orders/{order.OrderId}");
        getOrderReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", customerToken);
        var getOrderResp = await _client.SendAsync(getOrderReq);
        getOrderResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var orderDetail = (await getOrderResp.Content.ReadFromJsonAsync<ApiResponse<OrderDetailDto>>())!.Data!;

        orderDetail.Status.Should().Be(OrderStatus.Shipped);
        orderDetail.ShippingCarrier.Should().Be("شرکت ملی پست");
        orderDetail.TrackingNumber.Should().Be(trackingNum);
        orderDetail.TrackingUrl.Should().Be(trackingUrl);

        // Update shipment to Delivered
        var deliverReq = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/admin/shipments/{shipment.Id}/status")
        {
            Content = JsonContent.Create(new UpdateShipmentStatusRequestDto(
                Status: ShippingStatus.Delivered,
                Notes: "تحویل مشتری شد"))
        };
        deliverReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var deliverResp = await _client.SendAsync(deliverReq);
        deliverResp.StatusCode.Should().Be(HttpStatusCode.OK);

        // Order detail should now be Delivered
        var getDeliveredReq = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/storefront/orders/{order.OrderId}");
        getDeliveredReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", customerToken);
        var getDeliveredResp = await _client.SendAsync(getDeliveredReq);
        var deliveredOrder = (await getDeliveredResp.Content.ReadFromJsonAsync<ApiResponse<OrderDetailDto>>())!.Data!;
        deliveredOrder.Status.Should().Be(OrderStatus.Delivered);
    }
}

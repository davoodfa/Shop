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
using Shop.Application.Modules.Pricing;
using Shop.Application.Modules.Promotions;
using Shop.Application.Modules.Shipping;
using Shop.Domain.Modules.Orders;
using Shop.Domain.Modules.Pricing;
using Xunit;

namespace Shop.IntegrationTests.Controllers;

public class PurchaseFlowTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public PurchaseFlowTests(CustomWebApplicationFactory factory)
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
        var email = $"customer_{suffix}@shop.local";
        var pass = "Customer@123456";

        var regResp = await _client.PostAsJsonAsync("/api/v1/auth/register", new RegisterRequestDto(
            Email: email,
            Password: pass,
            FirstName: "Customer",
            LastName: suffix,
            PhoneNumber: "09121112233"));
        regResp.StatusCode.Should().Be(HttpStatusCode.OK);

        var loginResp = await _client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequestDto(email, pass));
        var loginResult = await loginResp.Content.ReadFromJsonAsync<ApiResponse<AuthResponseDto>>();
        return loginResult!.Data!.AccessToken;
    }

    private async Task<(Guid ProductId, Guid VariantId)> SetupProductWithStockAsync(string suffix, decimal price, int initialStock)
    {
        var adminToken = await GetAdminTokenAsync();

        // 1. Create Product
        var prodReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/products")
        {
            Content = JsonContent.Create(new CreateProductRequestDto($"Product {suffix}", $"prod-purch-{suffix}", price))
        };
        prodReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var prodResp = await _client.SendAsync(prodReq);
        prodResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var product = (await prodResp.Content.ReadFromJsonAsync<ApiResponse<ProductDetailDto>>())!.Data!;

        // 2. Create Variant
        var sku = $"SKU-{suffix}".ToUpperInvariant();
        var varReq = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/products/{product.Id}/variants")
        {
            Content = JsonContent.Create(new CreateVariantRequestDto(sku, price))
        };
        varReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var varResp = await _client.SendAsync(varReq);
        varResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var variant = (await varResp.Content.ReadFromJsonAsync<ApiResponse<ProductVariantDto>>())!.Data!;

        // 3. Receive stock
        var stockReq = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/inventory/stock/{variant.Id}/receive")
        {
            Content = JsonContent.Create(new StockReceiveRequestDto(initialStock, "Initial purchase test receipt"))
        };
        stockReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var stockResp = await _client.SendAsync(stockReq);
        stockResp.StatusCode.Should().Be(HttpStatusCode.OK);

        return (product.Id, variant.Id);
    }

    private async Task<ShippingMethodDto> SetupShippingMethodAsync(string name, decimal cost)
    {
        var adminToken = await GetAdminTokenAsync();
        var req = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/shipping/methods")
        {
            Content = JsonContent.Create(new CreateShippingMethodRequestDto(name, cost, "Express 24h", EstimatedDays: 1))
        };
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var resp = await _client.SendAsync(req);
        resp.StatusCode.Should().Be(HttpStatusCode.OK);
        return (await resp.Content.ReadFromJsonAsync<ApiResponse<ShippingMethodDto>>())!.Data!;
    }

    private async Task<CouponDto> SetupCouponAsync(string code, decimal discountPercentage)
    {
        var adminToken = await GetAdminTokenAsync();
        var req = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/promotions/coupons")
        {
            Content = JsonContent.Create(new CreateCouponRequestDto(
                Code: code,
                DiscountType: DiscountType.Percentage,
                DiscountValue: discountPercentage,
                Description: $"{discountPercentage}% discount",
                UsageLimit: 100))
        };
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var resp = await _client.SendAsync(req);
        resp.StatusCode.Should().Be(HttpStatusCode.OK);
        return (await resp.Content.ReadFromJsonAsync<ApiResponse<CouponDto>>())!.Data!;
    }

    [Fact]
    public async Task CompletePurchaseFlow_FromCartToCheckoutAndCancellation_ShouldSucceedAndSynchronizeInventory()
    {
        var suffix = Guid.NewGuid().ToString("N")[..6];
        var customerToken = await RegisterAndLoginCustomerAsync(suffix);
        var adminToken = await GetAdminTokenAsync();

        var (_, variantId) = await SetupProductWithStockAsync(suffix, price: 100m, initialStock: 10);
        var shippingMethod = await SetupShippingMethodAsync($"Standard {suffix}", cost: 15m);
        var coupon = await SetupCouponAsync($"OFF10_{suffix}", discountPercentage: 10m);

        // 1. Add item to cart
        var addCartReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/storefront/cart/items")
        {
            Content = JsonContent.Create(new AddItemToCartRequestDto(variantId, Quantity: 2))
        };
        addCartReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", customerToken);
        var addCartResp = await _client.SendAsync(addCartReq);
        addCartResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var cart = (await addCartResp.Content.ReadFromJsonAsync<ApiResponse<CartDto>>())!.Data!;
        cart.Items.Should().HaveCount(1);
        cart.Items[0].Quantity.Should().Be(2);
        cart.Subtotal.Should().Be(200m);

        // 2. Apply Coupon
        var applyCouponReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/storefront/cart/coupon")
        {
            Content = JsonContent.Create(new ApplyCouponRequestDto(coupon.Code))
        };
        applyCouponReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", customerToken);
        var applyCouponResp = await _client.SendAsync(applyCouponReq);
        applyCouponResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var cartWithCoupon = (await applyCouponResp.Content.ReadFromJsonAsync<ApiResponse<CartDto>>())!.Data!;
        cartWithCoupon.CouponCode.Should().Be(coupon.Code);
        cartWithCoupon.DiscountAmount.Should().Be(20m); // 10% of 200

        // 3. Estimate Checkout
        var shippingAddress = new AddressDto("John Doe", "123 High St", "Tehran", "1234567890", "Iran", "09121111111");
        var estimateReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/storefront/checkout/estimate")
        {
            Content = JsonContent.Create(new CheckoutEstimateRequestDto(
                GuestId: null,
                ShippingMethodId: shippingMethod.Id,
                ShippingAddress: shippingAddress))
        };
        estimateReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", customerToken);
        var estimateResp = await _client.SendAsync(estimateReq);
        estimateResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var estimate = (await estimateResp.Content.ReadFromJsonAsync<ApiResponse<CheckoutEstimateDto>>())!.Data!;
        estimate.Subtotal.Should().Be(200m);
        estimate.DiscountAmount.Should().Be(20m);
        estimate.ShippingFee.Should().Be(15m);
        estimate.CanProceedToOrder.Should().BeTrue();

        // 4. Submit Checkout
        var idempotencyKey = $"idem-{Guid.NewGuid():N}";
        var checkoutReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/storefront/checkout/order")
        {
            Content = JsonContent.Create(new CreateOrderRequestDto(
                GuestId: null,
                CustomerEmail: $"customer_{suffix}@shop.local",
                CustomerPhone: "09121112233",
                ShippingAddress: shippingAddress,
                BillingAddress: shippingAddress,
                ShippingMethodId: shippingMethod.Id,
                Notes: "Leave at front door",
                IdempotencyKey: idempotencyKey))
        };
        checkoutReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", customerToken);
        var checkoutResp = await _client.SendAsync(checkoutReq);
        checkoutResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var orderConfirmation = (await checkoutResp.Content.ReadFromJsonAsync<ApiResponse<OrderConfirmationDto>>())!.Data!;

        orderConfirmation.Status.Should().Be(OrderStatus.PendingPayment);
        orderConfirmation.OrderNumber.Should().StartWith("ORD-");

        // 5. Verify stock reservation occurred (Available drops from 10 to 8, Reserved becomes 2)
        var stockSummaryReq = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/admin/inventory/stock/{variantId}");
        stockSummaryReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var stockSummaryResp = await _client.SendAsync(stockSummaryReq);
        stockSummaryResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var stockSummary = (await stockSummaryResp.Content.ReadFromJsonAsync<ApiResponse<StockSummaryDto>>())!.Data!;
        stockSummary.TotalOnHand.Should().Be(10);
        stockSummary.TotalReserved.Should().Be(2);
        stockSummary.TotalAvailable.Should().Be(8);

        // 6. Verify cart is now empty after successful checkout
        var getCartReq = new HttpRequestMessage(HttpMethod.Get, "/api/v1/storefront/cart");
        getCartReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", customerToken);
        var getCartResp = await _client.SendAsync(getCartReq);
        var cartAfterCheckout = (await getCartResp.Content.ReadFromJsonAsync<ApiResponse<CartDto>>())!.Data!;
        cartAfterCheckout.Items.Should().BeEmpty();

        // 7. Test Idempotency: Submit same checkout request with same key
        var repeatCheckoutReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/storefront/checkout/order")
        {
            Content = JsonContent.Create(new CreateOrderRequestDto(
                GuestId: null,
                CustomerEmail: $"customer_{suffix}@shop.local",
                CustomerPhone: "09121112233",
                ShippingAddress: shippingAddress,
                BillingAddress: shippingAddress,
                ShippingMethodId: shippingMethod.Id,
                Notes: "Duplicate attempt",
                IdempotencyKey: idempotencyKey))
        };
        repeatCheckoutReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", customerToken);
        var repeatCheckoutResp = await _client.SendAsync(repeatCheckoutReq);
        repeatCheckoutResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var repeatOrder = (await repeatCheckoutResp.Content.ReadFromJsonAsync<ApiResponse<OrderConfirmationDto>>())!.Data!;
        repeatOrder.OrderId.Should().Be(orderConfirmation.OrderId);
        repeatOrder.OrderNumber.Should().Be(orderConfirmation.OrderNumber);

        // 8. Cancel Order & Verify Stock Reservation Released
        var cancelReq = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/storefront/orders/{orderConfirmation.OrderId}/cancel")
        {
            Content = JsonContent.Create(new CancelOrderRequestDto("Customer changed mind"))
        };
        cancelReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", customerToken);
        var cancelResp = await _client.SendAsync(cancelReq);
        cancelResp.StatusCode.Should().Be(HttpStatusCode.OK);

        // Verify order is cancelled
        var getOrderReq = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/storefront/orders/{orderConfirmation.OrderId}");
        getOrderReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", customerToken);
        var getOrderResp = await _client.SendAsync(getOrderReq);
        var cancelledOrder = (await getOrderResp.Content.ReadFromJsonAsync<ApiResponse<OrderDetailDto>>())!.Data!;
        cancelledOrder.Status.Should().Be(OrderStatus.Cancelled);

        // Verify stock reservation released back to available (Available reverts to 10, Reserved to 0)
        var releasedStockSummaryReq = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/admin/inventory/stock/{variantId}");
        releasedStockSummaryReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var releasedStockResp = await _client.SendAsync(releasedStockSummaryReq);
        var releasedStock = (await releasedStockResp.Content.ReadFromJsonAsync<ApiResponse<StockSummaryDto>>())!.Data!;
        releasedStock.TotalOnHand.Should().Be(10);
        releasedStock.TotalReserved.Should().Be(0);
        releasedStock.TotalAvailable.Should().Be(10);
    }

    [Fact]
    public async Task Checkout_WithInsufficientStock_ShouldFailWithBadRequest()
    {
        var suffix = Guid.NewGuid().ToString("N")[..6];
        var customerToken = await RegisterAndLoginCustomerAsync(suffix);

        // Only 1 item in stock
        var (_, variantId) = await SetupProductWithStockAsync(suffix, price: 50m, initialStock: 1);
        var shippingMethod = await SetupShippingMethodAsync($"Speedy {suffix}", cost: 10m);

        // Add 5 items to cart
        var addCartReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/storefront/cart/items")
        {
            Content = JsonContent.Create(new AddItemToCartRequestDto(variantId, Quantity: 5))
        };
        addCartReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", customerToken);
        await _client.SendAsync(addCartReq);

        // Checkout attempt should fail with 400 Bad Request
        var shippingAddress = new AddressDto("Jane Doe", "456 Side St", "Isfahan", "0987654321", "Iran", "09122222222");
        var checkoutReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/storefront/checkout/order")
        {
            Content = JsonContent.Create(new CreateOrderRequestDto(
                GuestId: null,
                CustomerEmail: $"customer_{suffix}@shop.local",
                CustomerPhone: "09122222222",
                ShippingAddress: shippingAddress,
                BillingAddress: shippingAddress,
                ShippingMethodId: shippingMethod.Id,
                Notes: null,
                IdempotencyKey: null))
        };
        checkoutReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", customerToken);
        var checkoutResp = await _client.SendAsync(checkoutReq);

        checkoutResp.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var error = await checkoutResp.Content.ReadFromJsonAsync<Microsoft.AspNetCore.Mvc.ProblemDetails>();
        error!.Title.Should().Be("Checkout.InsufficientStock");
    }
}

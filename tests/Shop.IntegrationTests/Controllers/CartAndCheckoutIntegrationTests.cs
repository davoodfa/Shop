using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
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
using Shop.Infrastructure.Persistence;
using Xunit;

namespace Shop.IntegrationTests.Controllers;

public class CartAndCheckoutIntegrationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;
    private readonly CustomWebApplicationFactory _factory;
    private readonly JsonSerializerOptions _jsonOptions = new() { PropertyNameCaseInsensitive = true };

    public CartAndCheckoutIntegrationTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    private async Task<string> GetAdminTokenAsync()
    {
        var loginResponse = await _client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequestDto("admin@shop.local", "Admin@123456"));
        var loginResult = await loginResponse.Content.ReadFromJsonAsync<ApiResponse<AuthResponseDto>>(_jsonOptions);
        return loginResult!.Data!.AccessToken;
    }

    private async Task<string> RegisterAndLoginCustomerAsync(string suffix)
    {
        var email = $"customer_p6_{suffix}_{Guid.NewGuid():N}@shop.local";
        var pass = "Customer@123456";

        var regResp = await _client.PostAsJsonAsync("/api/v1/auth/register", new RegisterRequestDto(
            Email: email,
            Password: pass,
            FirstName: "کاربر",
            LastName: suffix,
            PhoneNumber: "09123456789"));
        regResp.StatusCode.Should().Be(HttpStatusCode.OK);

        var loginResp = await _client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequestDto(email, pass));
        var loginResult = await loginResp.Content.ReadFromJsonAsync<ApiResponse<AuthResponseDto>>(_jsonOptions);
        return loginResult!.Data!.AccessToken;
    }

    private async Task<(Guid ProductId, Guid VariantId)> SetupProductWithStockAsync(string suffix, decimal price, int initialStock)
    {
        var adminToken = await GetAdminTokenAsync();

        var cleanSuffix = suffix.ToLowerInvariant().Replace('_', '-');
        var slug = $"prod-p6-{cleanSuffix}-{Guid.NewGuid():N}".ToLowerInvariant();
        var prodReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/products")
        {
            Content = JsonContent.Create(new CreateProductRequestDto($"محصول {suffix}", slug, price))
        };
        prodReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var prodResp = await _client.SendAsync(prodReq);
        prodResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var product = (await prodResp.Content.ReadFromJsonAsync<ApiResponse<ProductDetailDto>>(_jsonOptions))!.Data!;

        var sku = $"S6{Guid.NewGuid():N}"[..12].ToUpperInvariant();
        var varReq = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/products/{product.Id}/variants")
        {
            Content = JsonContent.Create(new CreateVariantRequestDto(sku, price))
        };
        varReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var varResp = await _client.SendAsync(varReq);
        varResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var variant = (await varResp.Content.ReadFromJsonAsync<ApiResponse<ProductVariantDto>>(_jsonOptions))!.Data!;

        var recReq = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/inventory/stock/{variant.Id}/receive")
        {
            Content = JsonContent.Create(new StockReceiveRequestDto(initialStock, "Initial Stock Phase 6"))
        };
        recReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var recResp = await _client.SendAsync(recReq);
        recResp.StatusCode.Should().Be(HttpStatusCode.OK);

        return (product.Id, variant.Id);
    }

    private async Task<Guid> GetActiveShippingMethodIdAsync()
    {
        var response = await _client.GetAsync("/api/v1/storefront/shipping-methods");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var methods = (await response.Content.ReadFromJsonAsync<ApiResponse<IReadOnlyList<ShippingMethodDto>>>(_jsonOptions))!.Data!;
        methods.Should().NotBeEmpty();
        return methods.First().Id;
    }

    private async Task<string> CreateFixedCouponAsync(string code, decimal discountAmount)
    {
        var adminToken = await GetAdminTokenAsync();
        var req = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/promotions/coupons")
        {
            Content = JsonContent.Create(new CreateCouponRequestDto(
                Code: code,
                DiscountType: DiscountType.FixedAmount,
                DiscountValue: discountAmount,
                MinOrderAmount: 0,
                UsageLimit: 100,
                PerCustomerUsageLimit: 5,
                StartDateUtc: DateTime.UtcNow.AddDays(-1),
                EndDateUtc: DateTime.UtcNow.AddDays(10)))
        };
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var resp = await _client.SendAsync(req);
        resp.StatusCode.Should().Be(HttpStatusCode.OK);
        return code;
    }

    [Fact]
    public async Task GuestCartOperations_AddByVariantId_UpdateAndRemoveByItemId_AndCoupon_ShouldSucceed()
    {
        // Arrange
        var guestId = Guid.NewGuid();
        var (_, variantId) = await SetupProductWithStockAsync("GUEST1", 50000m, 20);
        var couponCode = $"COUPON-{Guid.NewGuid():N}"[..12].ToUpperInvariant();
        await CreateFixedCouponAsync(couponCode, 15000m);

        // 1. Add item using storefront payload format {"variantId": ..., "quantity": 2, "guestId": ...}
        var addPayload = new { variantId = variantId, quantity = 2, guestId = guestId };
        var addResp = await _client.PostAsJsonAsync("/api/v1/storefront/cart/items", addPayload);
        addResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var cart = (await addResp.Content.ReadFromJsonAsync<ApiResponse<CartDto>>(_jsonOptions))!.Data!;

        cart.Items.Should().HaveCount(1);
        cart.ItemsCount.Should().Be(2);
        cart.Subtotal.Should().Be(100000m);
        cart.FinalTotal.Should().Be(100000m);

        var cartItemId = cart.Items[0].Id;

        // 2. Update item quantity using CartItem.Id (as sent by cart.vue updateQuantity(item.id, qty))
        var updatePayload = new { quantity = 4, guestId = guestId };
        var updateResp = await _client.PutAsJsonAsync($"/api/v1/storefront/cart/items/{cartItemId}", updatePayload);
        updateResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var updatedCart = (await updateResp.Content.ReadFromJsonAsync<ApiResponse<CartDto>>(_jsonOptions))!.Data!;

        updatedCart.ItemsCount.Should().Be(4);
        updatedCart.Subtotal.Should().Be(200000m);

        // 3. Apply coupon using storefront format {"code": couponCode, "guestId": guestId}
        var couponPayload = new { code = couponCode, guestId = guestId };
        var couponResp = await _client.PostAsJsonAsync("/api/v1/storefront/cart/coupon", couponPayload);
        couponResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var couponCart = (await couponResp.Content.ReadFromJsonAsync<ApiResponse<CartDto>>(_jsonOptions))!.Data!;

        couponCart.CouponCode.Should().Be(couponCode);
        couponCart.DiscountAmount.Should().Be(15000m);
        couponCart.FinalTotal.Should().Be(185000m);

        // 4. Remove item using CartItem.Id (as sent by cart.vue removeItem(item.id))
        var deleteResp = await _client.DeleteAsync($"/api/v1/storefront/cart/items/{cartItemId}?guestId={guestId}");
        deleteResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var emptyCart = (await deleteResp.Content.ReadFromJsonAsync<ApiResponse<CartDto>>(_jsonOptions))!.Data!;

        emptyCart.Items.Should().BeEmpty();
        emptyCart.ItemsCount.Should().Be(0);
        emptyCart.FinalTotal.Should().Be(0m);
    }

    [Fact]
    public async Task GuestCart_ShouldAutoMergeIntoCustomerCart_WhenCustomerLogsInAndLoadsCart()
    {
        // Arrange
        var guestId = Guid.NewGuid();
        var (_, variantA) = await SetupProductWithStockAsync("MERGE_A", 30000m, 10);
        var (_, variantB) = await SetupProductWithStockAsync("MERGE_B", 40000m, 10);

        // Guest adds Item A
        var guestAdd = await _client.PostAsJsonAsync("/api/v1/storefront/cart/items", new { variantId = variantA, quantity = 2, guestId = guestId });
        guestAdd.StatusCode.Should().Be(HttpStatusCode.OK);

        // Customer registers and adds Item B to their authenticated cart
        var customerToken = await RegisterAndLoginCustomerAsync("AutoMerge");
        var custClient = _factory.CreateClient();
        custClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", customerToken);

        var custAdd = await custClient.PostAsJsonAsync("/api/v1/storefront/cart/items", new { variantId = variantB, quantity = 1 });
        custAdd.StatusCode.Should().Be(HttpStatusCode.OK);

        // Act: Customer visits cart passing their previous guestId
        var mergeGetResp = await custClient.GetAsync($"/api/v1/storefront/cart?guestId={guestId}");
        mergeGetResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var mergedCart = (await mergeGetResp.Content.ReadFromJsonAsync<ApiResponse<CartDto>>(_jsonOptions))!.Data!;

        // Assert: Cart now has both variant A (qty 2) and variant B (qty 1)
        mergedCart.Items.Should().HaveCount(2);
        mergedCart.ItemsCount.Should().Be(3);
        mergedCart.Subtotal.Should().Be(100000m); // (30,000 * 2) + (40,000 * 1) = 100,000

        // Verify guest cart in DB was merged and deleted
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ShopDbContext>();
        var oldGuestCart = await db.Carts.FirstOrDefaultAsync(c => c.GuestId == guestId);
        oldGuestCart.Should().BeNull();
    }

    [Fact]
    public async Task ExplicitCartMerge_Endpoint_ShouldMergeItemsAndClearGuestCart()
    {
        // Arrange
        var guestId = Guid.NewGuid();
        var (_, variant) = await SetupProductWithStockAsync("EXP_MERGE", 25000m, 10);

        // Guest adds Item
        await _client.PostAsJsonAsync("/api/v1/storefront/cart/items", new { variantId = variant, quantity = 3, guestId = guestId });

        // Authenticated customer calls explicit /merge endpoint
        var customerToken = await RegisterAndLoginCustomerAsync("ExpMerge");
        var custClient = _factory.CreateClient();
        custClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", customerToken);

        // Act
        var mergeResp = await custClient.PostAsJsonAsync("/api/v1/storefront/cart/merge", new { guestId = guestId });
        mergeResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var mergedCart = (await mergeResp.Content.ReadFromJsonAsync<ApiResponse<CartDto>>(_jsonOptions))!.Data!;

        // Assert
        mergedCart.Items.Should().HaveCount(1);
        mergedCart.Items[0].ProductVariantId.Should().Be(variant);
        mergedCart.Items[0].Quantity.Should().Be(3);
    }

    [Fact]
    public async Task CheckoutEstimate_WithFlatPersianAddress_ShouldCalculateTotalsAndAllowProceeding()
    {
        // Arrange
        var customerToken = await RegisterAndLoginCustomerAsync("Estimate");
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", customerToken);

        var (_, variantId) = await SetupProductWithStockAsync("EST_PROD", 75000m, 15);
        await client.PostAsJsonAsync("/api/v1/storefront/cart/items", new { variantId = variantId, quantity = 2 });

        var shippingMethodId = await GetActiveShippingMethodIdAsync();

        // Act: Frontend sends flat address properties
        var estimatePayload = new
        {
            shippingMethodId = shippingMethodId,
            province = "تهران",
            city = "تهران",
            postalCode = "1987654321",
            country = "ایران"
        };
        var resp = await client.PostAsJsonAsync("/api/v1/storefront/checkout/estimate", estimatePayload);
        resp.StatusCode.Should().Be(HttpStatusCode.OK);
        var estimate = (await resp.Content.ReadFromJsonAsync<ApiResponse<CheckoutEstimateDto>>(_jsonOptions))!.Data!;

        // Assert
        estimate.Subtotal.Should().Be(150000m);
        estimate.CanProceedToOrder.Should().BeTrue();
        estimate.BlockingIssues.Should().BeEmpty();
        estimate.TotalAmount.Should().BeGreaterThanOrEqualTo(150000m);
    }

    [Fact]
    public async Task CreateOrder_WithPersianStorefrontFormat_ShouldCreateOrder_ReserveStock_AndProvidePaymentUrl()
    {
        // Arrange
        var customerToken = await RegisterAndLoginCustomerAsync("OrderCheckout");
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", customerToken);

        var (_, variantId) = await SetupProductWithStockAsync("ORD_PROD", 80000m, 10);
        await client.PostAsJsonAsync("/api/v1/storefront/cart/items", new { variantId = variantId, quantity = 2 });

        var shippingMethodId = await GetActiveShippingMethodIdAsync();

        // Act: Storefront checkout submission without explicit customerEmail (auto-resolved from JWT)
        var orderRequest = new
        {
            shippingMethodId = shippingMethodId,
            shippingAddress = new
            {
                firstName = "مهدی",
                lastName = "رضایی",
                phoneNumber = "09123456789",
                country = "ایران",
                province = "تهران",
                city = "تهران",
                postalCode = "1999912345",
                streetAddress = "خیابان ملاصدرا بعد از پل شیراز پلاک ۴۰",
                unit = "واحد ۳"
            },
            customerNotes = "لطفاً زنگ واحد ۳ را بزنید و بسته را تحویل دهید.",
            idempotencyKey = $"ord-e2e-{Guid.NewGuid():N}"
        };

        var orderResp = await client.PostAsJsonAsync("/api/v1/storefront/checkout/order", orderRequest);
        orderResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var orderConfirmation = (await orderResp.Content.ReadFromJsonAsync<ApiResponse<OrderConfirmationDto>>(_jsonOptions))!.Data!;

        // Assert Order
        orderConfirmation.OrderId.Should().NotBeEmpty();
        orderConfirmation.OrderNumber.Should().StartWith("ORD-");
        orderConfirmation.Status.Should().Be(OrderStatus.PendingPayment);
        orderConfirmation.TotalAmount.Should().BeGreaterThanOrEqualTo(160000m);

        // Verify Cart was cleared
        var cartResp = await client.GetAsync("/api/v1/storefront/cart");
        var cart = (await cartResp.Content.ReadFromJsonAsync<ApiResponse<CartDto>>(_jsonOptions))!.Data!;
        cart.Items.Should().BeEmpty();

        // Verify Stock Reservation in DB
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ShopDbContext>();
            var stockSummary = await db.StockItems.Where(s => s.ProductVariantId == variantId).FirstOrDefaultAsync();
            stockSummary.Should().NotBeNull();
            stockSummary!.QuantityReserved.Should().Be(2);
            stockSummary.QuantityAvailable.Should().Be(8);
        }

        // Verify Payment Initiation returns paymentUrl (for frontend redirect)
        var initResp = await client.PostAsJsonAsync($"/api/v1/storefront/payments/orders/{orderConfirmation.OrderId}/initiate", new { providerName = "Fake" });
        initResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var initResult = (await initResp.Content.ReadFromJsonAsync<ApiResponse<PaymentInitiationResponseDto>>(_jsonOptions))!.Data!;

        initResult.PaymentUrl.Should().NotBeNullOrWhiteSpace();
        initResult.PaymentUrl.Should().Contain(initResult.Authority);
    }

    [Fact]
    public async Task Checkout_MultiItemAtomicRollback_WhenReservationFails_ShouldNotLeakReservations()
    {
        // Arrange: Item 1 has 5 stock, Item 2 has 2 stock
        var (_, variant1) = await SetupProductWithStockAsync("ROLLBACK_1", 10000m, 5);
        var (_, variant2) = await SetupProductWithStockAsync("ROLLBACK_2", 20000m, 2);

        var customerToken = await RegisterAndLoginCustomerAsync("AtomicRollback");
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", customerToken);

        // Add 2 of Item 1 and 2 of Item 2
        await client.PostAsJsonAsync("/api/v1/storefront/cart/items", new { variantId = variant1, quantity = 2 });
        await client.PostAsJsonAsync("/api/v1/storefront/cart/items", new { variantId = variant2, quantity = 2 });

        // Concurrently deplete Item 2 stock before order creation so reservation fails on Item 2
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ShopDbContext>();
            var stockItem2 = await db.StockItems.FirstAsync(s => s.ProductVariantId == variant2);
            stockItem2.AdjustQuantity(0);
            await db.SaveChangesAsync();
        }

        var shippingMethodId = await GetActiveShippingMethodIdAsync();

        // Act: Attempt to place order
        var orderRequest = new
        {
            shippingMethodId = shippingMethodId,
            shippingAddress = new
            {
                firstName = "علی",
                lastName = "محمدی",
                phoneNumber = "09120001122",
                country = "ایران",
                province = "تهران",
                city = "تهران",
                postalCode = "1234567890",
                streetAddress = "خیابان پیروزی"
            },
            idempotencyKey = $"ord-fail-{Guid.NewGuid():N}"
        };

        var orderResp = await client.PostAsJsonAsync("/api/v1/storefront/checkout/order", orderRequest);
        orderResp.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        // Assert: Item 1 reservation was never locked or was cleanly rolled back (QuantityReserved == 0)
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ShopDbContext>();
            var stockItem1 = await db.StockItems.FirstAsync(s => s.ProductVariantId == variant1);
            stockItem1.QuantityReserved.Should().Be(0);
            stockItem1.QuantityAvailable.Should().Be(5);
        }
    }

    [Fact]
    public async Task OrphanedOrDeletedCartVariant_ShouldBePrunedAutomatically_AndNotBlockCheckout()
    {
        // Arrange: Customer adds a valid product and also has an orphaned variant in DB cart
        var customerToken = await RegisterAndLoginCustomerAsync("StaleCart");
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", customerToken);

        var (_, validVariantId) = await SetupProductWithStockAsync("VALID_ITEM", 30000m, 50);
        var (deletedProductId, deletedVariantId) = await SetupProductWithStockAsync("DELETED_ITEM", 20000m, 10);

        await client.PostAsJsonAsync("/api/v1/storefront/cart/items", new { variantId = validVariantId, quantity = 2 });
        await client.PostAsJsonAsync("/api/v1/storefront/cart/items", new { variantId = deletedVariantId, quantity = 1 });

        // Simulate orphaned CartItem directly (e.g., variant hard-deleted or left over from older DB state)
        var orphanVariantId = Guid.NewGuid();
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ShopDbContext>();
            var cart = await db.Carts.Include(c => c.Items).FirstAsync(c => c.Items.Any(i => i.ProductVariantId == validVariantId));
            cart.AddItem(orphanVariantId, 1);
            await db.SaveChangesAsync();
        }

        // Also delete the second product via Admin API (which should clean its CartItems immediately)
        var adminToken = await GetAdminTokenAsync();
        var delReq = new HttpRequestMessage(HttpMethod.Delete, $"/api/v1/admin/products/{deletedProductId}");
        delReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var delResp = await _client.SendAsync(delReq);
        delResp.StatusCode.Should().Be(HttpStatusCode.OK);

        // Act 1: Estimate checkout directly (even before GET /cart) should prune orphaned item and proceed cleanly
        var shippingMethodId = await GetActiveShippingMethodIdAsync();
        var estimateResp = await client.PostAsJsonAsync("/api/v1/storefront/checkout/estimate", new
        {
            shippingMethodId = shippingMethodId,
            province = "قم",
            city = "قم",
            postalCode = "3711153385",
            country = "ایران"
        });
        estimateResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var estimate = (await estimateResp.Content.ReadFromJsonAsync<ApiResponse<CheckoutEstimateDto>>(_jsonOptions))!.Data!;

        // Assert 1: Only valid item remains and checkout is NOT blocked
        estimate.CanProceedToOrder.Should().BeTrue();
        estimate.BlockingIssues.Should().BeEmpty();
        estimate.Items.Should().HaveCount(1);
        estimate.Items[0].ProductVariantId.Should().Be(validVariantId);
        estimate.Subtotal.Should().Be(60000m);

        // Act 2: GET /cart also reflects cleaned cart and DB has no orphaned CartItems
        var cartResp = await client.GetAsync("/api/v1/storefront/cart");
        cartResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var cartDto = (await cartResp.Content.ReadFromJsonAsync<ApiResponse<CartDto>>(_jsonOptions))!.Data!;
        cartDto.Items.Should().HaveCount(1);
        cartDto.Items[0].ProductVariantId.Should().Be(validVariantId);

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ShopDbContext>();
            var hasOrphan = await db.CartItems.AnyAsync(ci => ci.ProductVariantId == orphanVariantId || ci.ProductVariantId == deletedVariantId);
            hasOrphan.Should().BeFalse();
        }
    }

    [Fact]
    public async Task InactiveVariantInCart_ShouldBlockCheckoutWithPersianProductName_InsteadOfRawGuid()
    {
        // Arrange
        var customerToken = await RegisterAndLoginCustomerAsync("InactiveVar");
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", customerToken);

        var (productId, variantId) = await SetupProductWithStockAsync("INACTIVE_VAR", 45000m, 10);
        await client.PostAsJsonAsync("/api/v1/storefront/cart/items", new { variantId = variantId, quantity = 1 });

        // Admin deactivates the variant
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ShopDbContext>();
            var variant = await db.ProductVariants.FirstAsync(v => v.Id == variantId);
            variant.SetActive(false);
            await db.SaveChangesAsync();
        }

        // Act: Estimate checkout
        var shippingMethodId = await GetActiveShippingMethodIdAsync();
        var estimateResp = await client.PostAsJsonAsync("/api/v1/storefront/checkout/estimate", new
        {
            shippingMethodId = shippingMethodId,
            province = "تهران",
            city = "تهران",
            postalCode = "1987654321",
            country = "ایران"
        });
        estimateResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var estimate = (await estimateResp.Content.ReadFromJsonAsync<ApiResponse<CheckoutEstimateDto>>(_jsonOptions))!.Data!;

        // Assert
        estimate.CanProceedToOrder.Should().BeFalse();
        estimate.BlockingIssues.Should().ContainSingle();
        estimate.BlockingIssues[0].Should().Contain("INACTIVE_VAR");
        estimate.BlockingIssues[0].Should().NotContain(variantId.ToString());
        estimate.Items.Should().ContainSingle();
        estimate.Items[0].IsAvailable.Should().BeFalse();

        // Act 2: Attempt to create order should fail with BadRequest
        var orderResp = await client.PostAsJsonAsync("/api/v1/storefront/checkout/order", new
        {
            shippingMethodId = shippingMethodId,
            shippingAddress = new
            {
                firstName = "رضا",
                lastName = "فراهانی",
                phoneNumber = "09120001122",
                country = "ایران",
                province = "قم",
                city = "قم",
                postalCode = "3711153385",
                streetAddress = "خیابان استقلال"
            },
            idempotencyKey = $"ord-inactive-{Guid.NewGuid():N}"
        });
        orderResp.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
}

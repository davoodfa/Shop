using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shop.Api.Common;
using Shop.Application.Common;
using Shop.Application.Modules.Catalog;
using Shop.Application.Modules.Checkout;
using Shop.Application.Modules.Identity;
using Shop.Application.Modules.Inventory;
using Shop.Application.Modules.Orders;
using Shop.Application.Modules.Payments;
using Shop.Application.Modules.Shipping;
using Shop.Domain.Modules.Orders;
using Shop.Domain.Modules.Payments;
using Shop.Infrastructure.Persistence;
using Shop.Infrastructure.Services.Payments;
using Xunit;

namespace Shop.IntegrationTests.Controllers;

public class OrderAndPaymentIntegrationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;
    private readonly CustomWebApplicationFactory _factory;
    private readonly JsonSerializerOptions _jsonOptions = new() { PropertyNameCaseInsensitive = true };

    public OrderAndPaymentIntegrationTests(CustomWebApplicationFactory factory)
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
        var email = $"cust_p7_{suffix.ToLowerInvariant().Replace('_', '-')}_{Guid.NewGuid():N}@shop.local";
        var pass = "Customer@123456";

        var regResp = await _client.PostAsJsonAsync("/api/v1/auth/register", new RegisterRequestDto(
            Email: email,
            Password: pass,
            FirstName: "خریدار",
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
        var slug = $"prod-p7-{cleanSuffix}-{Guid.NewGuid():N}".ToLowerInvariant();
        var prodReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/products")
        {
            Content = JsonContent.Create(new CreateProductRequestDto($"محصول {suffix}", slug, price))
        };
        prodReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var prodResp = await _client.SendAsync(prodReq);
        prodResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var product = (await prodResp.Content.ReadFromJsonAsync<ApiResponse<ProductDetailDto>>(_jsonOptions))!.Data!;

        var sku = $"S7{Guid.NewGuid():N}"[..12].ToUpperInvariant();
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
            Content = JsonContent.Create(new StockReceiveRequestDto(initialStock, "Initial Stock Phase 7"))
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
        return methods.First().Id;
    }

    private async Task<OrderConfirmationDto> CreateTestOrderAsync(HttpClient customerClient, Guid variantId, int quantity = 2)
    {
        await customerClient.PostAsJsonAsync("/api/v1/storefront/cart/items", new { variantId = variantId, quantity = quantity });
        var shippingMethodId = await GetActiveShippingMethodIdAsync();

        var orderRequest = new
        {
            shippingMethodId = shippingMethodId,
            shippingAddress = new
            {
                firstName = "رضا",
                lastName = "صادقی",
                phoneNumber = "09121112233",
                country = "ایران",
                province = "تهران",
                city = "تهران",
                postalCode = "1998765432",
                streetAddress = "خیابان سهروردی شمالی پلاک ۱۲",
                unit = "واحد ۴"
            },
            customerNotes = "تحویل بین ساعت ۹ تا ۱۲ صبح",
            idempotencyKey = $"ord-p7-{Guid.NewGuid():N}"
        };

        var orderResp = await customerClient.PostAsJsonAsync("/api/v1/storefront/checkout/order", orderRequest);
        orderResp.StatusCode.Should().Be(HttpStatusCode.OK);
        return (await orderResp.Content.ReadFromJsonAsync<ApiResponse<OrderConfirmationDto>>(_jsonOptions))!.Data!;
    }

    [Fact]
    public async Task GetAvailablePaymentProviders_ShouldReturnSeededGateways()
    {
        var resp = await _client.GetAsync("/api/v1/storefront/payments/providers");
        resp.StatusCode.Should().Be(HttpStatusCode.OK);
        var providers = (await resp.Content.ReadFromJsonAsync<ApiResponse<IReadOnlyList<PaymentProviderDto>>>(_jsonOptions))!.Data!;

        // Only gateways that are seeded and active should be returned
        providers.Should().Contain(p => p.Name == "zibal");
        providers.Should().Contain(p => p.Name == "zarinpal");
        var zp = providers.First(p => p.Name == "zarinpal");
        zp.DisplayName.Should().Contain("زرین‌پال");
        var zb = providers.First(p => p.Name == "zibal");
        zb.DisplayName.Should().Contain("زیبال");
        // Both seeded gateways are sandbox by default
        zp.IsSandbox.Should().BeTrue();
        zb.IsSandbox.Should().BeTrue();
    }

    [Fact]
    public async Task Order_FullLifecycle_FromPendingPaymentToDelivered_ShouldSucceed()
    {
        // 1. Arrange & Create Order
        var customerToken = await RegisterAndLoginCustomerAsync("Lifecycle");
        var custClient = _factory.CreateClient();
        custClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", customerToken);

        var (_, variantId) = await SetupProductWithStockAsync("LIFECYCLE", 60000m, 10);
        var order = await CreateTestOrderAsync(custClient, variantId, 2);

        var adminToken = await GetAdminTokenAsync();
        var adminClient = _factory.CreateClient();
        adminClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);

        // 2. Customer initiates payment via ZarinPal
        var initResp = await custClient.PostAsJsonAsync($"/api/v1/storefront/payments/orders/{order.OrderId}/initiate", new { providerName = "ZarinPal" });
        initResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var initData = (await initResp.Content.ReadFromJsonAsync<ApiResponse<PaymentInitiationResponseDto>>(_jsonOptions))!.Data!;
        initData.Authority.Should().StartWith("A00");

        // 3. Callback verifies payment and transitions order to Paid
        var callbackResp = await custClient.GetAsync($"/api/v1/storefront/payments/callback/ZarinPal?authority={initData.Authority}&status=OK");
        callbackResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var verifyData = (await callbackResp.Content.ReadFromJsonAsync<ApiResponse<PaymentVerificationResponseDto>>(_jsonOptions))!.Data!;
        verifyData.IsSuccess.Should().BeTrue();
        verifyData.Status.Should().Be(PaymentStatus.Succeeded);

        // Verify order is now Paid and inventory reservations committed
        var orderDetailResp = await custClient.GetAsync($"/api/v1/storefront/orders/{order.OrderId}");
        var orderDetail = (await orderDetailResp.Content.ReadFromJsonAsync<ApiResponse<OrderDetailDto>>(_jsonOptions))!.Data!;
        orderDetail.Status.Should().Be(OrderStatus.Paid);

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ShopDbContext>();
            var stock = await db.StockItems.FirstAsync(s => s.ProductVariantId == variantId);
            stock.QuantityReserved.Should().Be(0); // Reservation committed
            stock.QuantityOnHand.Should().Be(8);   // Stock deducted permanently
        }

        // 4. Admin moves to Processing
        var procResp = await adminClient.PutAsJsonAsync($"/api/v1/admin/orders/{order.OrderId}/status", new { status = OrderStatus.Processing, comment = "بسته‌بندی در انبار مرکزی" });
        procResp.StatusCode.Should().Be(HttpStatusCode.OK);

        // 5. Admin moves to Shipped
        var shipResp = await adminClient.PutAsJsonAsync($"/api/v1/admin/orders/{order.OrderId}/status", new { status = OrderStatus.Shipped, comment = "تحویل به سفیر ارسال سریع" });
        shipResp.StatusCode.Should().Be(HttpStatusCode.OK);

        // 6. Admin moves to Delivered
        var delivResp = await adminClient.PutAsJsonAsync($"/api/v1/admin/orders/{order.OrderId}/status", new { status = OrderStatus.Delivered, comment = "تحویل قطعی به مشتری و دریافت امضا" });
        delivResp.StatusCode.Should().Be(HttpStatusCode.OK);

        // 7. Verify status history reflects all steps
        var finalOrderResp = await adminClient.GetAsync($"/api/v1/admin/orders/{order.OrderId}");
        var finalOrder = (await finalOrderResp.Content.ReadFromJsonAsync<ApiResponse<OrderDetailDto>>(_jsonOptions))!.Data!;
        finalOrder.Status.Should().Be(OrderStatus.Delivered);
        finalOrder.StatusHistory.Should().HaveCount(5); // PendingPayment -> Paid -> Processing -> Shipped -> Delivered
    }

    [Fact]
    public async Task Order_InvalidStatusTransition_ShouldBeRejectedWithBadRequest()
    {
        // Arrange
        var customerToken = await RegisterAndLoginCustomerAsync("InvalidTrans");
        var custClient = _factory.CreateClient();
        custClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", customerToken);

        var (_, variantId) = await SetupProductWithStockAsync("INVTRANS", 40000m, 10);
        var order = await CreateTestOrderAsync(custClient, variantId, 1);

        var adminToken = await GetAdminTokenAsync();
        var adminClient = _factory.CreateClient();
        adminClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);

        // Act: Try to jump from PendingPayment straight to Delivered (invalid!)
        var badResp = await adminClient.PutAsJsonAsync($"/api/v1/admin/orders/{order.OrderId}/status", new { status = OrderStatus.Delivered, comment = "Direct jump" });
        badResp.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Order_Cancellation_WhenPaid_ShouldRestockInventoryAndMarkRefundRequired()
    {
        // Arrange: Place order and pay for it
        var customerToken = await RegisterAndLoginCustomerAsync("RestockCancel");
        var custClient = _factory.CreateClient();
        custClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", customerToken);

        var (_, variantId) = await SetupProductWithStockAsync("RESTOCK", 50000m, 10);
        var order = await CreateTestOrderAsync(custClient, variantId, 3); // 3 items

        // Pay for order
        var initResp = await custClient.PostAsJsonAsync($"/api/v1/storefront/payments/orders/{order.OrderId}/initiate", new { providerName = "Fake" });
        var initData = (await initResp.Content.ReadFromJsonAsync<ApiResponse<PaymentInitiationResponseDto>>(_jsonOptions))!.Data!;
        await custClient.GetAsync($"/api/v1/storefront/payments/callback/Fake?authority={initData.Authority}&status=OK");

        // Verify stock was committed (10 - 3 = 7 on hand)
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ShopDbContext>();
            var stock = await db.StockItems.FirstAsync(s => s.ProductVariantId == variantId);
            stock.QuantityOnHand.Should().Be(7);
        }

        // Act: Cancel the Paid order
        var cancelResp = await custClient.PostAsJsonAsync($"/api/v1/storefront/orders/{order.OrderId}/cancel", new { reason = "انصراف مشتری قبل از ارسال" });
        cancelResp.StatusCode.Should().Be(HttpStatusCode.OK);

        // Assert: Order status is Cancelled, refund is marked required
        var orderResp = await custClient.GetAsync($"/api/v1/storefront/orders/{order.OrderId}");
        var orderDetail = (await orderResp.Content.ReadFromJsonAsync<ApiResponse<OrderDetailDto>>(_jsonOptions))!.Data!;
        orderDetail.Status.Should().Be(OrderStatus.Cancelled);
        orderDetail.Cancellation.Should().NotBeNull();
        orderDetail.Cancellation!.RefundRequired.Should().BeTrue();

        // Assert: Stock was restocked back to 10!
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ShopDbContext>();
            var stock = await db.StockItems.FirstAsync(s => s.ProductVariantId == variantId);
            stock.QuantityOnHand.Should().Be(10);
            stock.QuantityReserved.Should().Be(0);
        }
    }

    [Fact]
    public async Task Order_Notes_InternalNotesShouldNotBeVisibleToCustomer()
    {
        // Arrange
        var customerToken = await RegisterAndLoginCustomerAsync("NotesCust");
        var custClient = _factory.CreateClient();
        custClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", customerToken);

        var (_, variantId) = await SetupProductWithStockAsync("NOTES", 35000m, 5);
        var order = await CreateTestOrderAsync(custClient, variantId, 1);

        var adminToken = await GetAdminTokenAsync();
        var adminClient = _factory.CreateClient();
        adminClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);

        // Admin adds internal note
        await adminClient.PostAsJsonAsync($"/api/v1/admin/orders/{order.OrderId}/notes", new { note = "یادداشت کاملاً محرمانه مدیریتی", isCustomerVisible = false });

        // Customer adds public note
        await custClient.PostAsJsonAsync($"/api/v1/storefront/orders/{order.OrderId}/notes", new { note = "یادداشت مشتری برای زمان ارسال" });

        // Act: Customer views notes
        var custNotesResp = await custClient.GetAsync($"/api/v1/storefront/orders/{order.OrderId}/notes");
        var custNotes = (await custNotesResp.Content.ReadFromJsonAsync<ApiResponse<IReadOnlyList<OrderNoteDto>>>(_jsonOptions))!.Data!;

        // Assert: Customer sees only the customer note, not the internal note!
        custNotes.Should().HaveCount(1);
        custNotes[0].Note.Should().Be("یادداشت مشتری برای زمان ارسال");

        // Act: Admin views notes
        var adminNotesResp = await adminClient.GetAsync($"/api/v1/admin/orders/{order.OrderId}/notes");
        var adminNotes = (await adminNotesResp.Content.ReadFromJsonAsync<ApiResponse<IReadOnlyList<OrderNoteDto>>>(_jsonOptions))!.Data!;

        // Assert: Admin sees both notes
        adminNotes.Should().HaveCount(2);
        adminNotes.Should().Contain(n => n.Note == "یادداشت کاملاً محرمانه مدیریتی");
    }

    [Fact]
    public async Task Payment_PartialAndFullRefund_ShouldUpdatePaymentAndOrderStateAccurately()
    {
        // Arrange: Create and pay for order ($100,000)
        var customerToken = await RegisterAndLoginCustomerAsync("RefundFlow");
        var custClient = _factory.CreateClient();
        custClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", customerToken);

        var (_, variantId) = await SetupProductWithStockAsync("REFUND", 50000m, 10);
        var order = await CreateTestOrderAsync(custClient, variantId, 2);

        var initResp = await custClient.PostAsJsonAsync($"/api/v1/storefront/payments/orders/{order.OrderId}/initiate", new { providerName = "Fake" });
        var initData = (await initResp.Content.ReadFromJsonAsync<ApiResponse<PaymentInitiationResponseDto>>(_jsonOptions))!.Data!;
        await custClient.GetAsync($"/api/v1/storefront/payments/callback/Fake?authority={initData.Authority}&status=OK");

        var adminToken = await GetAdminTokenAsync();
        var adminClient = _factory.CreateClient();
        adminClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);

        // 1. Partial refund of 40,000
        var refundResp1 = await adminClient.PostAsJsonAsync($"/api/v1/admin/payments/order/{order.OrderId}/refund", new { amount = 40000m, reason = "بازگشت یک قلم کالا" });
        refundResp1.StatusCode.Should().Be(HttpStatusCode.OK);

        var paymentResp1 = await adminClient.GetAsync($"/api/v1/admin/payments/order/{order.OrderId}");
        var payment1 = (await paymentResp1.Content.ReadFromJsonAsync<ApiResponse<PaymentDto>>(_jsonOptions))!.Data!;
        payment1.Status.Should().Be(PaymentStatus.PartiallyRefunded);
        payment1.AmountRefunded.Should().Be(40000m);

        // 2. Over-refund attempt should fail
        var badRefund = await adminClient.PostAsJsonAsync($"/api/v1/admin/payments/order/{order.OrderId}/refund", new { amount = 900000m, reason = "مبلغ نامعتبر" });
        badRefund.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        // 3. Complete refund of remaining balance
        var remaining = payment1.Amount - payment1.AmountRefunded;
        var refundResp2 = await adminClient.PostAsJsonAsync($"/api/v1/admin/payments/order/{order.OrderId}/refund", new { amount = remaining, reason = "تسویه کامل بازپرداخت" });
        refundResp2.StatusCode.Should().Be(HttpStatusCode.OK);

        var paymentResp2 = await adminClient.GetAsync($"/api/v1/admin/payments/order/{order.OrderId}");
        var payment2 = (await paymentResp2.Content.ReadFromJsonAsync<ApiResponse<PaymentDto>>(_jsonOptions))!.Data!;
        payment2.Status.Should().Be(PaymentStatus.Refunded);
        payment2.AmountRefunded.Should().Be(payment1.Amount);

        // Order status should automatically transition to Refunded
        var orderFinalResp = await adminClient.GetAsync($"/api/v1/admin/orders/{order.OrderId}");
        var orderFinal = (await orderFinalResp.Content.ReadFromJsonAsync<ApiResponse<OrderDetailDto>>(_jsonOptions))!.Data!;
        orderFinal.Status.Should().Be(OrderStatus.Refunded);
    }
}

using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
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
using Shop.Domain.Modules.Orders;
using Shop.Domain.Modules.Payments;
using Xunit;

namespace Shop.IntegrationTests.Controllers;

public class PaymentEndpointsTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public PaymentEndpointsTests(CustomWebApplicationFactory factory)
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
        var email = $"customer_pay_{suffix}@shop.local";
        var pass = "Customer@123456";

        var regResp = await _client.PostAsJsonAsync("/api/v1/auth/register", new RegisterRequestDto(
            Email: email,
            Password: pass,
            FirstName: "Payment",
            LastName: suffix,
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
            Content = JsonContent.Create(new CreateProductRequestDto($"PayProduct {suffix}", $"prod-pay-{suffix}", price))
        };
        prodReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var prodResp = await _client.SendAsync(prodReq);
        var product = (await prodResp.Content.ReadFromJsonAsync<ApiResponse<ProductDetailDto>>())!.Data!;

        var sku = $"SKU-PAY-{suffix}".ToUpperInvariant();
        var varReq = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/products/{product.Id}/variants")
        {
            Content = JsonContent.Create(new CreateVariantRequestDto(sku, price))
        };
        varReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var varResp = await _client.SendAsync(varReq);
        var variant = (await varResp.Content.ReadFromJsonAsync<ApiResponse<ProductVariantDto>>())!.Data!;

        var stockReq = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/inventory/stock/{variant.Id}/receive")
        {
            Content = JsonContent.Create(new StockReceiveRequestDto(initialStock, "Initial stock for payment test"))
        };
        stockReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        await _client.SendAsync(stockReq);

        return (product.Id, variant.Id);
    }

    private async Task<ShippingMethodDto> SetupShippingMethodAsync(string name, decimal cost)
    {
        var adminToken = await GetAdminTokenAsync();
        var req = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/shipping/methods")
        {
            Content = JsonContent.Create(new CreateShippingMethodRequestDto(name, cost, "Express", EstimatedDays: 1))
        };
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var resp = await _client.SendAsync(req);
        return (await resp.Content.ReadFromJsonAsync<ApiResponse<ShippingMethodDto>>())!.Data!;
    }

    private async Task<OrderConfirmationDto> PlaceTestOrderAsync(string customerToken, Guid variantId, Guid shippingMethodId, string suffix)
    {
        // 1. Add item to cart
        var addCartReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/storefront/cart/items")
        {
            Content = JsonContent.Create(new AddItemToCartRequestDto(variantId, Quantity: 1))
        };
        addCartReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", customerToken);
        await _client.SendAsync(addCartReq);

        // 2. Checkout
        var shippingAddress = new AddressDto("Payment Tester", "St 123", "Tehran", "1234567890", "Iran", "09129998877");
        var checkoutReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/storefront/checkout/order")
        {
            Content = JsonContent.Create(new CreateOrderRequestDto(
                GuestId: null,
                CustomerEmail: $"customer_pay_{suffix}@shop.local",
                CustomerPhone: "09129998877",
                ShippingAddress: shippingAddress,
                BillingAddress: shippingAddress,
                ShippingMethodId: shippingMethodId,
                Notes: "Handle with care",
                IdempotencyKey: $"idem-{suffix}"))
        };
        checkoutReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", customerToken);
        var checkoutResp = await _client.SendAsync(checkoutReq);
        checkoutResp.StatusCode.Should().Be(HttpStatusCode.OK);
        return (await checkoutResp.Content.ReadFromJsonAsync<ApiResponse<OrderConfirmationDto>>())!.Data!;
    }

    [Fact]
    public async Task SuccessfulPaymentFlow_Initiate_VerifyCallback_ShouldSetOrderToPaid_AndCommitInventory()
    {
        var suffix = Guid.NewGuid().ToString("N")[..6];
        var customerToken = await RegisterAndLoginCustomerAsync(suffix);
        var adminToken = await GetAdminTokenAsync();

        var (_, variantId) = await SetupProductWithStockAsync(suffix, price: 100m, initialStock: 5);
        var shipping = await SetupShippingMethodAsync($"Ship {suffix}", cost: 10m);

        var order = await PlaceTestOrderAsync(customerToken, variantId, shipping.Id, suffix);

        // 1. Initiate Payment
        var initReq = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/storefront/payments/orders/{order.OrderId}/initiate")
        {
            Content = JsonContent.Create(new InitiatePaymentRequestDto("Fake"))
        };
        initReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", customerToken);
        var initResp = await _client.SendAsync(initReq);
        initResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var initData = (await initResp.Content.ReadFromJsonAsync<ApiResponse<PaymentInitiationResponseDto>>())!.Data!;
        initData.Authority.Should().NotBeNullOrWhiteSpace();
        initData.TrackingNumber.Should().StartWith("PAY-");

        // 2. Process Successful Callback (Simulating user returned with successful authority)
        var callbackUrl = $"/api/v1/storefront/payments/callback/Fake?authority={initData.Authority}&status=OK";
        var callbackResp = await _client.GetAsync(callbackUrl);
        callbackResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var verifyData = (await callbackResp.Content.ReadFromJsonAsync<ApiResponse<PaymentVerificationResponseDto>>())!.Data!;
        verifyData.IsSuccess.Should().BeTrue();
        verifyData.Status.Should().Be(PaymentStatus.Succeeded);
        verifyData.ReferenceNumber.Should().NotBeNullOrWhiteSpace();
        verifyData.MaskedCardNumber.Should().Be("6037-99**-****-4321");

        // 3. Verify Order status is now Paid
        var getOrderReq = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/storefront/orders/{order.OrderId}");
        getOrderReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", customerToken);
        var getOrderResp = await _client.SendAsync(getOrderReq);
        var orderDetail = (await getOrderResp.Content.ReadFromJsonAsync<ApiResponse<OrderDetailDto>>())!.Data!;
        orderDetail.Status.Should().Be(OrderStatus.Paid);

        // 4. Verify Stock was committed (OnHand drops from 5 to 4, Reserved is 0, Available is 4)
        var stockReq = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/admin/inventory/stock/{variantId}");
        stockReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var stockResp = await _client.SendAsync(stockReq);
        var stockSummary = (await stockResp.Content.ReadFromJsonAsync<ApiResponse<StockSummaryDto>>())!.Data!;
        stockSummary.TotalOnHand.Should().Be(4);
        stockSummary.TotalReserved.Should().Be(0);
        stockSummary.TotalAvailable.Should().Be(4);

        // 5. Test Duplicate Callback Idempotency: Repeating same callback returns same success without errors
        var repeatCallbackResp = await _client.GetAsync(callbackUrl);
        repeatCallbackResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var repeatVerifyData = (await repeatCallbackResp.Content.ReadFromJsonAsync<ApiResponse<PaymentVerificationResponseDto>>())!.Data!;
        repeatVerifyData.IsSuccess.Should().BeTrue();
        repeatVerifyData.PaymentId.Should().Be(verifyData.PaymentId);
        repeatVerifyData.ReferenceNumber.Should().Be(verifyData.ReferenceNumber);

        // 6. Test Double Payment Prevention: Trying to initiate payment on already Paid order returns 409 Conflict
        var doublePayReq = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/storefront/payments/orders/{order.OrderId}/initiate")
        {
            Content = JsonContent.Create(new InitiatePaymentRequestDto("Fake"))
        };
        doublePayReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", customerToken);
        var doublePayResp = await _client.SendAsync(doublePayReq);
        doublePayResp.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task FailedPayment_ShouldMarkPaymentFailed_AndKeepOrderInPendingPayment()
    {
        var suffix = Guid.NewGuid().ToString("N")[..6];
        var customerToken = await RegisterAndLoginCustomerAsync(suffix);
        var adminToken = await GetAdminTokenAsync();

        var (_, variantId) = await SetupProductWithStockAsync(suffix, price: 80m, initialStock: 3);
        var shipping = await SetupShippingMethodAsync($"Ship {suffix}", cost: 10m);

        var order = await PlaceTestOrderAsync(customerToken, variantId, shipping.Id, suffix);

        // 1. Initiate Payment
        var initReq = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/storefront/payments/orders/{order.OrderId}/initiate")
        {
            Content = JsonContent.Create(new InitiatePaymentRequestDto("Fake"))
        };
        initReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", customerToken);
        var initResp = await _client.SendAsync(initReq);
        var initData = (await initResp.Content.ReadFromJsonAsync<ApiResponse<PaymentInitiationResponseDto>>())!.Data!;

        // 2. Callback returns failure (e.g. status=NOK or user cancelled)
        var callbackUrl = $"/api/v1/storefront/payments/callback/Fake?authority={initData.Authority}&status=NOK";
        var callbackResp = await _client.GetAsync(callbackUrl);
        callbackResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var verifyData = (await callbackResp.Content.ReadFromJsonAsync<ApiResponse<PaymentVerificationResponseDto>>())!.Data!;
        verifyData.IsSuccess.Should().BeFalse();
        verifyData.Status.Should().Be(PaymentStatus.Failed);
        verifyData.ErrorMessage.Should().Contain("rejected or cancelled");

        // 3. Verify Order status is STILL PendingPayment (not false Paid)
        var getOrderReq = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/storefront/orders/{order.OrderId}");
        getOrderReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", customerToken);
        var getOrderResp = await _client.SendAsync(getOrderReq);
        var orderDetail = (await getOrderResp.Content.ReadFromJsonAsync<ApiResponse<OrderDetailDto>>())!.Data!;
        orderDetail.Status.Should().Be(OrderStatus.PendingPayment);

        // 4. Verify Stock is STILL safely reserved (OnHand=3, Reserved=1, Available=2)
        var stockReq = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/admin/inventory/stock/{variantId}");
        stockReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var stockResp = await _client.SendAsync(stockReq);
        var stockSummary = (await stockResp.Content.ReadFromJsonAsync<ApiResponse<StockSummaryDto>>())!.Data!;
        stockSummary.TotalOnHand.Should().Be(3);
        stockSummary.TotalReserved.Should().Be(1);
        stockSummary.TotalAvailable.Should().Be(2);
    }

    [Fact]
    public async Task InvalidCallback_WithMissingOrNonExistentAuthority_ShouldReturnError()
    {
        // 1. Missing authority
        var missingResp = await _client.GetAsync("/api/v1/storefront/payments/callback/Fake");
        missingResp.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        // 2. Non-existent authority
        var notFoundResp = await _client.GetAsync("/api/v1/storefront/payments/callback/Fake?authority=FAKE-NON-EXISTENT");
        notFoundResp.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task OrderCancellation_ShouldReleaseStockReservation()
    {
        var suffix = Guid.NewGuid().ToString("N")[..6];
        var customerToken = await RegisterAndLoginCustomerAsync(suffix);
        var adminToken = await GetAdminTokenAsync();

        var (_, variantId) = await SetupProductWithStockAsync(suffix, price: 60m, initialStock: 5);
        var shipping = await SetupShippingMethodAsync($"Ship {suffix}", cost: 10m);

        var order = await PlaceTestOrderAsync(customerToken, variantId, shipping.Id, suffix);

        // Cancel the order
        var cancelReq = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/storefront/orders/{order.OrderId}/cancel")
        {
            Content = JsonContent.Create(new CancelOrderRequestDto("Customer changed plan"))
        };
        cancelReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", customerToken);
        var cancelResp = await _client.SendAsync(cancelReq);
        cancelResp.StatusCode.Should().Be(HttpStatusCode.OK);

        // Verify stock reservation released back to available (5 on hand, 0 reserved, 5 available)
        var stockReq = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/admin/inventory/stock/{variantId}");
        stockReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var stockResp = await _client.SendAsync(stockReq);
        var stockSummary = (await stockResp.Content.ReadFromJsonAsync<ApiResponse<StockSummaryDto>>())!.Data!;
        stockSummary.TotalOnHand.Should().Be(5);
        stockSummary.TotalReserved.Should().Be(0);
        stockSummary.TotalAvailable.Should().Be(5);
    }

    [Fact]
    public async Task Refund_OnPaidOrder_ShouldSucceedAndTransitionStatuses()
    {
        var suffix = Guid.NewGuid().ToString("N")[..6];
        var customerToken = await RegisterAndLoginCustomerAsync(suffix);
        var adminToken = await GetAdminTokenAsync();

        var (_, variantId) = await SetupProductWithStockAsync(suffix, price: 100m, initialStock: 5);
        var shipping = await SetupShippingMethodAsync($"Ship {suffix}", cost: 10m);

        var order = await PlaceTestOrderAsync(customerToken, variantId, shipping.Id, suffix);

        // Pay the order
        var initReq = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/storefront/payments/orders/{order.OrderId}/initiate")
        {
            Content = JsonContent.Create(new InitiatePaymentRequestDto("Fake"))
        };
        initReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", customerToken);
        var initResp = await _client.SendAsync(initReq);
        var initData = (await initResp.Content.ReadFromJsonAsync<ApiResponse<PaymentInitiationResponseDto>>())!.Data!;

        await _client.GetAsync($"/api/v1/storefront/payments/callback/Fake?authority={initData.Authority}&status=OK");

        // Admin refunds the full amount
        var refundReq = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/payments/order/{order.OrderId}/refund")
        {
            Content = JsonContent.Create(new RefundPaymentRequestDto(order.TotalAmount, "Customer requested return"))
        };
        refundReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var refundResp = await _client.SendAsync(refundReq);
        refundResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var refundResult = (await refundResp.Content.ReadFromJsonAsync<ApiResponse<PaymentRefundResponseDto>>())!.Data!;
        refundResult.IsSuccess.Should().BeTrue();
        refundResult.RefundReferenceNumber.Should().StartWith("RFND-");

        // Verify order is now Refunded
        var getOrderReq = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/storefront/orders/{order.OrderId}");
        getOrderReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", customerToken);
        var getOrderResp = await _client.SendAsync(getOrderReq);
        var orderDetail = (await getOrderResp.Content.ReadFromJsonAsync<ApiResponse<OrderDetailDto>>())!.Data!;
        orderDetail.Status.Should().Be(OrderStatus.Refunded);
    }

    [Fact]
    public async Task OrderNotes_AddAndRetrieve_CustomerAndAdmin_ShouldWorkCorrectly()
    {
        var suffix = Guid.NewGuid().ToString("N")[..6];
        var customerToken = await RegisterAndLoginCustomerAsync(suffix);
        var adminToken = await GetAdminTokenAsync();

        var (_, variantId) = await SetupProductWithStockAsync(suffix, price: 50m, initialStock: 5);
        var shipping = await SetupShippingMethodAsync($"Ship {suffix}", cost: 10m);

        var order = await PlaceTestOrderAsync(customerToken, variantId, shipping.Id, suffix);

        // Customer adds note
        var custNoteReq = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/storefront/orders/{order.OrderId}/notes")
        {
            Content = JsonContent.Create(new AddOrderNoteRequestDto("Please ring the bell twice", IsCustomerVisible: true))
        };
        custNoteReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", customerToken);
        var custNoteResp = await _client.SendAsync(custNoteReq);
        custNoteResp.StatusCode.Should().Be(HttpStatusCode.OK);

        // Admin adds internal note
        var adminNoteReq = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/orders/{order.OrderId}/notes")
        {
            Content = JsonContent.Create(new AddOrderNoteRequestDto("Customer called support for delivery window", IsCustomerVisible: false))
        };
        adminNoteReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var adminNoteResp = await _client.SendAsync(adminNoteReq);
        adminNoteResp.StatusCode.Should().Be(HttpStatusCode.OK);

        // Customer gets notes (should ONLY see customer-visible notes)
        var getCustNotesReq = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/storefront/orders/{order.OrderId}/notes");
        getCustNotesReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", customerToken);
        var getCustNotesResp = await _client.SendAsync(getCustNotesReq);
        var custNotes = (await getCustNotesResp.Content.ReadFromJsonAsync<ApiResponse<IReadOnlyList<OrderNoteDto>>>())!.Data!;
        custNotes.Should().HaveCount(1);
        custNotes[0].Note.Should().Be("Please ring the bell twice");

        // Admin gets all notes (should see both internal and customer visible)
        var getAdminNotesReq = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/admin/orders/{order.OrderId}/notes");
        getAdminNotesReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var getAdminNotesResp = await _client.SendAsync(getAdminNotesReq);
        var adminNotes = (await getAdminNotesResp.Content.ReadFromJsonAsync<ApiResponse<IReadOnlyList<OrderNoteDto>>>())!.Data!;
        adminNotes.Should().HaveCount(2);
    }

    [Fact]
    public async Task RefundPaymentById_AndSearchFilters_ShouldWorkCorrectly()
    {
        var suffix = Guid.NewGuid().ToString("N")[..6];
        var customerToken = await RegisterAndLoginCustomerAsync(suffix);
        var adminToken = await GetAdminTokenAsync();

        var (_, variantId) = await SetupProductWithStockAsync(suffix, price: 100m, initialStock: 5);
        var shipping = await SetupShippingMethodAsync($"Ship {suffix}", cost: 10m);

        var order = await PlaceTestOrderAsync(customerToken, variantId, shipping.Id, suffix);

        // Initiate payment
        var initReq = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/storefront/payments/orders/{order.OrderId}/initiate")
        {
            Content = JsonContent.Create(new InitiatePaymentRequestDto("Fake"))
        };
        initReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", customerToken);
        var initResp = await _client.SendAsync(initReq);
        var initData = (await initResp.Content.ReadFromJsonAsync<ApiResponse<PaymentInitiationResponseDto>>())!.Data!;

        // Callback
        var cbResp = await _client.GetAsync($"/api/v1/storefront/payments/callback/Fake?authority={initData.Authority}&status=OK");
        cbResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var cbData = (await cbResp.Content.ReadFromJsonAsync<ApiResponse<PaymentVerificationResponseDto>>())!.Data!;
        cbData.IsSuccess.Should().BeTrue();
        cbData.Amount.Should().Be(order.TotalAmount);

        // Test filtering payments
        var filterReq = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/admin/payments?search={order.OrderNumber}&status=Succeeded");
        filterReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var filterResp = await _client.SendAsync(filterReq);
        filterResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var pagedPayments = (await filterResp.Content.ReadFromJsonAsync<ApiResponse<Shop.Application.Common.PagedList<PaymentSummaryDto>>>())!.Data!;
        pagedPayments.Items.Should().Contain(p => p.Id == initData.PaymentId);

        // Partial refund via paymentId
        var partialRefundReq = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/payments/{initData.PaymentId}/refund")
        {
            Content = JsonContent.Create(new RefundPaymentRequestDto(30m, "Partial refund for item defect"))
        };
        partialRefundReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var partialResp = await _client.SendAsync(partialRefundReq);
        partialResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var partialResult = (await partialResp.Content.ReadFromJsonAsync<ApiResponse<PaymentRefundResponseDto>>())!.Data!;
        partialResult.IsSuccess.Should().BeTrue();
        partialResult.RefundedAmount.Should().Be(30m);

        // Excessive refund should fail
        var excessiveReq = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/payments/{initData.PaymentId}/refund")
        {
            Content = JsonContent.Create(new RefundPaymentRequestDto(order.TotalAmount, "Excessive refund attempt"))
        };
        excessiveReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var excessiveResp = await _client.SendAsync(excessiveReq);
        excessiveResp.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        // Remaining refund
        var remainingAmount = order.TotalAmount - 30m;
        var fullRefundReq = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/payments/{initData.PaymentId}/refund")
        {
            Content = JsonContent.Create(new RefundPaymentRequestDto(remainingAmount, "Remaining full refund"))
        };
        fullRefundReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var fullResp = await _client.SendAsync(fullRefundReq);
        fullResp.StatusCode.Should().Be(HttpStatusCode.OK);
    }
}

using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using Shop.Api.Common;
using Shop.Api.Controllers.Admin;
using Shop.Api.Controllers.Storefront;
using Shop.Application.Common;
using Shop.Application.Modules.Cart;
using Shop.Application.Modules.Catalog;
using Shop.Application.Modules.Checkout;
using Shop.Application.Modules.Identity;
using Shop.Application.Modules.Inventory;
using Shop.Application.Modules.Orders;
using Shop.Application.Modules.Payments;
using Shop.Application.Modules.Reports;
using Shop.Application.Modules.Shipping;
using Shop.Domain.Modules.Orders;
using Shop.Domain.Modules.Payments;
using Shop.Domain.Modules.Shipping;
using Xunit;

namespace Shop.IntegrationTests.Controllers;

public class EndToEndFullLifecycleIntegrationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public EndToEndFullLifecycleIntegrationTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    private async Task<string> GetAdminTokenAsync()
    {
        var loginResponse = await _client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequestDto("admin@shop.local", "Admin@123456"));
        var loginResult = await loginResponse.Content.ReadFromJsonAsync<ApiResponse<AuthResponseDto>>();
        return loginResult!.Data!.AccessToken;
    }

    private async Task<OrderDetailDto> GetCustomerOrderAsync(Guid orderId, string token)
    {
        var req = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/storefront/orders/{orderId}");
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var resp = await _client.SendAsync(req);
        resp.StatusCode.Should().Be(HttpStatusCode.OK);
        return (await resp.Content.ReadFromJsonAsync<ApiResponse<OrderDetailDto>>())!.Data!;
    }

    [Fact]
    public async Task FullLifecycle_FromAdminProductCreationToCustomerDeliveryAndReview_ShouldSucceedCompletely()
    {
        var suffix = Guid.NewGuid().ToString("N")[..6];
        var adminToken = await GetAdminTokenAsync();

        // =========================================================================
        // STEP 1: Admin Creates Category and Brand
        // =========================================================================
        var catReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/categories")
        {
            Content = JsonContent.Create(new CreateCategoryRequestDto(
                Name: $"Category {suffix}",
                Slug: $"cat-e2e-{suffix}",
                Description: "E2E Category description",
                ImageUrl: null,
                ParentCategoryId: null,
                DisplayOrder: 1))
        };
        catReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var catResp = await _client.SendAsync(catReq);
        catResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var category = (await catResp.Content.ReadFromJsonAsync<ApiResponse<CategoryDto>>())!.Data!;

        var brandReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/brands")
        {
            Content = JsonContent.Create(new CreateBrandRequestDto(
                Name: $"Brand {suffix}",
                Slug: $"brand-e2e-{suffix}",
                Description: "E2E Brand description"))
        };
        brandReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var brandResp = await _client.SendAsync(brandReq);
        brandResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var brand = (await brandResp.Content.ReadFromJsonAsync<ApiResponse<BrandDto>>())!.Data!;

        // =========================================================================
        // STEP 2: Admin Creates Product, Variant, and Receives Physical Stock
        // =========================================================================
        var prodReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/products")
        {
            Content = JsonContent.Create(new CreateProductRequestDto(
                Name: $"Super Smartphone {suffix}",
                Slug: $"phone-e2e-{suffix}",
                BasePrice: 200m,
                ShortDescription: "Latest flagship phone",
                FullDescription: "Full detailed specs of the phone",
                BrandId: brand.Id,
                IsFeatured: true,
                MetaTitle: $"Buy Super Smartphone {suffix}",
                MetaDescription: "Best phone 2026",
                CategoryIds: new List<Guid> { category.Id }))
        };
        prodReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var prodResp = await _client.SendAsync(prodReq);
        prodResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var product = (await prodResp.Content.ReadFromJsonAsync<ApiResponse<ProductDetailDto>>())!.Data!;

        var sku = $"SKU-PHONE-{suffix}".ToUpperInvariant();
        var varReq = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/products/{product.Id}/variants")
        {
            Content = JsonContent.Create(new CreateVariantRequestDto(sku, Price: 200m))
        };
        varReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var varResp = await _client.SendAsync(varReq);
        varResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var variant = (await varResp.Content.ReadFromJsonAsync<ApiResponse<ProductVariantDto>>())!.Data!;

        // Receive 25 units physical stock
        var stockReq = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/inventory/stock/{variant.Id}/receive")
        {
            Content = JsonContent.Create(new StockReceiveRequestDto(25, "Initial batch delivery for launch"))
        };
        stockReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var stockResp = await _client.SendAsync(stockReq);
        stockResp.StatusCode.Should().Be(HttpStatusCode.OK);

        // Publish Product
        var pubReq = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/products/{product.Id}/publish");
        pubReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var pubResp = await _client.SendAsync(pubReq);
        pubResp.StatusCode.Should().Be(HttpStatusCode.OK);

        // =========================================================================
        // STEP 3: Admin Sets Up Shipping Method
        // =========================================================================
        var shipMethodReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/shipping/methods")
        {
            Content = JsonContent.Create(new CreateShippingMethodRequestDto($"Express Post {suffix}", Cost: 15m, "Fast express delivery", EstimatedDays: 2))
        };
        shipMethodReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var shipMethodResp = await _client.SendAsync(shipMethodReq);
        shipMethodResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var shippingMethod = (await shipMethodResp.Content.ReadFromJsonAsync<ApiResponse<ShippingMethodDto>>())!.Data!;

        // =========================================================================
        // STEP 4: Customer Registration & Storefront Browsing
        // =========================================================================
        var customerEmail = $"buyer_{suffix}@shop.local";
        var customerPass = "Buyer@Secure123";

        var regResp = await _client.PostAsJsonAsync("/api/v1/auth/register", new RegisterRequestDto(
            Email: customerEmail,
            Password: customerPass,
            FirstName: "Ali",
            LastName: "Rezaei",
            PhoneNumber: "09121234567"));
        regResp.StatusCode.Should().Be(HttpStatusCode.OK);

        var loginResp = await _client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequestDto(customerEmail, customerPass));
        loginResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var customerToken = (await loginResp.Content.ReadFromJsonAsync<ApiResponse<AuthResponseDto>>())!.Data!.AccessToken;

        // Customer views product on storefront
        var viewProdResp = await _client.GetAsync($"/api/v1/storefront/catalog/products/phone-e2e-{suffix}");
        viewProdResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var viewedProduct = (await viewProdResp.Content.ReadFromJsonAsync<ApiResponse<ProductDetailDto>>())!.Data!;
        viewedProduct.Name.Should().Be($"Super Smartphone {suffix}");

        // =========================================================================
        // STEP 5: Customer Adds Product to Cart & Checks Out
        // =========================================================================
        var addCartReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/storefront/cart/items")
        {
            Content = JsonContent.Create(new AddItemToCartRequestDto(variant.Id, Quantity: 2))
        };
        addCartReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", customerToken);
        var addCartResp = await _client.SendAsync(addCartReq);
        addCartResp.StatusCode.Should().Be(HttpStatusCode.OK);

        // Checkout: create order
        var shippingAddress = new AddressDto("Ali Rezaei", "Valiasr Ave No 120", "Tehran", "1234567890", "Iran", "09121234567");
        var checkoutReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/storefront/checkout/order")
        {
            Content = JsonContent.Create(new CreateOrderRequestDto(
                GuestId: null,
                CustomerEmail: customerEmail,
                CustomerPhone: "09121234567",
                ShippingAddress: shippingAddress,
                BillingAddress: shippingAddress,
                ShippingMethodId: shippingMethod.Id,
                Notes: "Handle with care",
                IdempotencyKey: $"IDEM-{suffix}"))
        };
        checkoutReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", customerToken);
        var checkoutResp = await _client.SendAsync(checkoutReq);
        checkoutResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var orderConfirmation = (await checkoutResp.Content.ReadFromJsonAsync<ApiResponse<OrderConfirmationDto>>())!.Data!;

        // Verify stock is reserved (OnHand=25, Reserved=2, Available=23)
        var stockSummary1Req = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/admin/inventory/stock/{variant.Id}");
        stockSummary1Req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var stockSummary1 = (await (await _client.SendAsync(stockSummary1Req)).Content.ReadFromJsonAsync<ApiResponse<StockSummaryDto>>())!.Data!;
        stockSummary1.TotalOnHand.Should().Be(25);
        stockSummary1.TotalReserved.Should().Be(2);
        stockSummary1.TotalAvailable.Should().Be(23);

        // =========================================================================
        // STEP 6: Customer Initiates Payment & Gateway Callback Confirms Success
        // =========================================================================
        var initPayReq = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/storefront/payments/orders/{orderConfirmation.OrderId}/initiate")
        {
            Content = JsonContent.Create(new InitiatePaymentRequestDto("Fake"))
        };
        initPayReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", customerToken);
        var initPayResp = await _client.SendAsync(initPayReq);
        initPayResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var initPayData = (await initPayResp.Content.ReadFromJsonAsync<ApiResponse<PaymentInitiationResponseDto>>())!.Data!;

        // Gateway returns success callback
        var callbackUrl = $"/api/v1/storefront/payments/callback/Fake?authority={initPayData.Authority}&status=OK";
        var callbackResp = await _client.GetAsync(callbackUrl);
        callbackResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var verifyPay = (await callbackResp.Content.ReadFromJsonAsync<ApiResponse<PaymentVerificationResponseDto>>())!.Data!;
        verifyPay.IsSuccess.Should().BeTrue();
        verifyPay.Status.Should().Be(PaymentStatus.Succeeded);

        // Verify Order is now PAID
        var paidOrder = await GetCustomerOrderAsync(orderConfirmation.OrderId, customerToken);
        paidOrder.Status.Should().Be(OrderStatus.Paid);

        // VERIFY STOCK COMMITMENT: Physical QuantityOnHand is now 23, Reserved is 0, Available is 23!
        var stockSummary2Req = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/admin/inventory/stock/{variant.Id}");
        stockSummary2Req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var stockSummary2 = (await (await _client.SendAsync(stockSummary2Req)).Content.ReadFromJsonAsync<ApiResponse<StockSummaryDto>>())!.Data!;
        stockSummary2.TotalOnHand.Should().Be(23); // Decremented from 25 to 23
        stockSummary2.TotalReserved.Should().Be(0); // Reservation released
        stockSummary2.TotalAvailable.Should().Be(23);

        // =========================================================================
        // STEP 7: Admin Creates Shipment with Tracking Number -> Shipped & Delivered
        // =========================================================================
        var trackingNumber = $"TRK-{suffix}-POST".ToUpperInvariant();
        var shipReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/shipments")
        {
            Content = JsonContent.Create(new CreateShipmentRequestDto(
                OrderId: orderConfirmation.OrderId,
                Carrier: "National Post",
                TrackingNumber: trackingNumber,
                TrackingUrl: null,
                EstimatedDeliveryDateUtc: null,
                Notes: "Dispatched from central hub"))
        };
        shipReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var shipResp = await _client.SendAsync(shipReq);
        shipResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var shipment = (await shipResp.Content.ReadFromJsonAsync<ApiResponse<ShipmentDto>>())!.Data!;
        shipment.TrackingNumber.Should().Be(trackingNumber);

        // Order is now Shipped
        var shippedOrder = await GetCustomerOrderAsync(orderConfirmation.OrderId, customerToken);
        shippedOrder.Status.Should().Be(OrderStatus.Shipped);

        // Courier marks shipment as Delivered
        var deliverReq = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/admin/shipments/{shipment.Id}/status")
        {
            Content = JsonContent.Create(new UpdateShipmentStatusRequestDto(ShippingStatus.Delivered, "Delivered and signed by recipient"))
        };
        deliverReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var deliverResp = await _client.SendAsync(deliverReq);
        deliverResp.StatusCode.Should().Be(HttpStatusCode.OK);

        // Order is now Delivered
        var deliveredOrder = await GetCustomerOrderAsync(orderConfirmation.OrderId, customerToken);
        deliveredOrder.Status.Should().Be(OrderStatus.Delivered);

        // =========================================================================
        // STEP 8: Customer Submits Product Review (Verified Purchase Check)
        // =========================================================================
        var revReq = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/storefront/catalog/products/{product.Id}/reviews")
        {
            Content = JsonContent.Create(new
            {
                Rating = 5,
                Title = "Amazing phone!",
                Comment = "High build quality, great camera and battery life. Highly recommended!"
            })
        };
        revReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", customerToken);
        var revResp = await _client.SendAsync(revReq);
        revResp.StatusCode.Should().Be(HttpStatusCode.Created);

        // Admin checks review queue and verifies IsVerifiedPurchase == true
        var adminRevReq = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/admin/reviews?productId={product.Id}");
        adminRevReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var adminRevResp = await _client.SendAsync(adminRevReq);
        adminRevResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var reviewList = (await adminRevResp.Content.ReadFromJsonAsync<ApiResponse<PagedList<ReviewAdminDto>>>())!.Data!;
        reviewList.Items.Should().NotBeEmpty();
        var review = reviewList.Items.First(r => r.ProductId == product.Id);
        review.IsVerifiedPurchase.Should().BeTrue(); // Confirmed verified buyer!
        review.Rating.Should().Be(5);

        // Admin approves review
        var approveReq = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/admin/reviews/{review.Id}/status")
        {
            Content = JsonContent.Create(new { Status = "Approved" })
        };
        approveReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var approveResp = await _client.SendAsync(approveReq);
        approveResp.StatusCode.Should().Be(HttpStatusCode.OK);

        // =========================================================================
        // STEP 9: Verify Storefront Reviews & Management Reporting
        // =========================================================================
        // Storefront reviews summary reflects the approved 5-star review
        var pubRevResp = await _client.GetAsync($"/api/v1/storefront/catalog/products/{product.Id}/reviews");
        pubRevResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var reviewsSummary = (await pubRevResp.Content.ReadFromJsonAsync<ApiResponse<ProductReviewsSummaryDto>>())!.Data!;
        reviewsSummary.TotalReviews.Should().Be(1);
        reviewsSummary.AverageRating.Should().Be(5m);
        reviewsSummary.Reviews.Items[0].IsVerifiedPurchase.Should().BeTrue();

        // Admin Sales & Inventory Reports reflect real operational data
        var salesReportReq = new HttpRequestMessage(HttpMethod.Get, "/api/v1/admin/reports/sales");
        salesReportReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var salesReport = (await (await _client.SendAsync(salesReportReq)).Content.ReadFromJsonAsync<ApiResponse<SalesReportDto>>())!.Data!;
        salesReport.TotalPaidOrders.Should().BeGreaterThan(0);
        salesReport.TotalGrossRevenue.Should().BeGreaterThan(0);

        var invReportReq = new HttpRequestMessage(HttpMethod.Get, "/api/v1/admin/reports/inventory");
        invReportReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var invReport = (await (await _client.SendAsync(invReportReq)).Content.ReadFromJsonAsync<ApiResponse<InventoryReportDto>>())!.Data!;
        invReport.TotalPhysicalStock.Should().BeGreaterThan(0);
        invReport.TotalAvailableStock.Should().BeGreaterThan(0);

        // STEP 10: Verify Health Endpoint
        var healthResp = await _client.GetAsync("/health");
        healthResp.StatusCode.Should().Be(HttpStatusCode.OK);
    }
}


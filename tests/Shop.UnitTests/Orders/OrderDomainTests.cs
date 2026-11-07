using FluentAssertions;
using Shop.Domain.Modules.Orders;
using Shop.Domain.Modules.Pricing;
using Shop.Domain.Modules.Promotions;
using Shop.Domain.Modules.Shipping;
using Xunit;

namespace Shop.UnitTests.Orders;

public class OrderDomainTests
{
    private Address CreateSampleAddress() =>
        new Address(
            fullName: "John Doe",
            streetLine1: "123 Main St",
            city: "Tehran",
            postalCode: "1234567890",
            country: "Iran",
            phoneNumber: "09123456789");

    [Fact]
    public void Order_Create_ShouldInitializeWithPendingPaymentAndStatusHistory()
    {
        var address = CreateSampleAddress();
        var order = Order.Create(
            orderNumber: "ORD-20261105-0001",
            customerEmail: "john@example.com",
            shippingAddress: address,
            shippingMethodName: "Express Courier",
            shippingFee: 50.00m,
            subtotal: 200.00m,
            discountAmount: 20.00m,
            taxAmount: 18.00m,
            totalAmount: 248.00m,
            currency: "IRR",
            customerId: Guid.NewGuid(),
            customerPhone: "09123456789",
            billingAddress: address,
            shippingMethodId: Guid.NewGuid(),
            couponCode: "SAVE20",
            idempotencyKey: "key-123",
            notes: "Please call upon arrival",
            createdBy: "Customer");

        order.OrderNumber.Should().Be("ORD-20261105-0001");
        order.Status.Should().Be(OrderStatus.PendingPayment);
        order.CustomerEmail.Should().Be("john@example.com");
        order.ShippingFee.Should().Be(50.00m);
        order.Subtotal.Should().Be(200.00m);
        order.DiscountAmount.Should().Be(20.00m);
        order.TaxAmount.Should().Be(18.00m);
        order.TotalAmount.Should().Be(248.00m);
        order.CouponCode.Should().Be("SAVE20");
        order.IdempotencyKey.Should().Be("key-123");
        order.StatusHistory.Should().HaveCount(1);
        order.StatusHistory.First().NewStatus.Should().Be(OrderStatus.PendingPayment);
        order.StatusHistory.First().PreviousStatus.Should().BeNull();
    }

    [Fact]
    public void Order_AddItem_ShouldPopulateOrderItemsCollection()
    {
        var address = CreateSampleAddress();
        var order = Order.Create(
            orderNumber: "ORD-20261105-0002",
            customerEmail: "john@example.com",
            shippingAddress: address,
            shippingMethodName: "Standard",
            shippingFee: 20.00m,
            subtotal: 250.00m,
            discountAmount: 20.00m,
            taxAmount: 23.00m,
            totalAmount: 273.00m);

        var item1 = order.AddItem(Guid.NewGuid(), Guid.NewGuid(), "Product A", "SKU-A", unitPrice: 100.00m, discountAmount: 10.00m, quantity: 2);
        var item2 = order.AddItem(Guid.NewGuid(), Guid.NewGuid(), "Product B", "SKU-B", unitPrice: 50.00m, discountAmount: 0m, quantity: 1);

        order.Items.Should().HaveCount(2);
        item1.TotalPrice.Should().Be(180.00m); // (100 - 10) * 2
        item2.TotalPrice.Should().Be(50.00m);
    }

    [Fact]
    public void Order_StatusTransitions_ValidFlow_ShouldSucceed()
    {
        var address = CreateSampleAddress();
        var order = Order.Create(
            orderNumber: "ORD-20261105-0003",
            customerEmail: "test@example.com",
            shippingAddress: address,
            shippingMethodName: "Standard",
            shippingFee: 10m,
            subtotal: 100m,
            discountAmount: 0m,
            taxAmount: 10m,
            totalAmount: 120m);

        order.ChangeStatus(OrderStatus.PaymentConfirmed, "Payment received via gateway", "System");
        order.Status.Should().Be(OrderStatus.PaymentConfirmed);

        order.ChangeStatus(OrderStatus.Processing, "Order is being packaged", "Warehouse");
        order.Status.Should().Be(OrderStatus.Processing);

        order.ChangeStatus(OrderStatus.Shipped, "Tracking number generated", "Logistics");
        order.Status.Should().Be(OrderStatus.Shipped);

        order.ChangeStatus(OrderStatus.Delivered, "Signed and delivered to customer", "Courier");
        order.Status.Should().Be(OrderStatus.Delivered);

        order.StatusHistory.Should().HaveCount(5); // Initial + 4 transitions
    }

    [Fact]
    public void Order_Cancel_WhenPendingPayment_ShouldSucceed()
    {
        var address = CreateSampleAddress();
        var order = Order.Create(
            orderNumber: "ORD-20261105-0004",
            customerEmail: "test@example.com",
            shippingAddress: address,
            shippingMethodName: "Standard",
            shippingFee: 10m,
            subtotal: 100m,
            discountAmount: 0m,
            taxAmount: 10m,
            totalAmount: 120m);

        order.Cancel("Customer decided not to pay", "Customer");

        order.Status.Should().Be(OrderStatus.Cancelled);
        order.StatusHistory.Last().Comment.Should().Be("Cancelled: Customer decided not to pay");
    }

    [Fact]
    public void Order_Cancel_WhenDelivered_ShouldThrowInvalidOperationException()
    {
        var address = CreateSampleAddress();
        var order = Order.Create(
            orderNumber: "ORD-20261105-0005",
            customerEmail: "test@example.com",
            shippingAddress: address,
            shippingMethodName: "Standard",
            shippingFee: 10m,
            subtotal: 100m,
            discountAmount: 0m,
            taxAmount: 10m,
            totalAmount: 120m);

        // Move through valid order lifecycle to Delivered
        order.ChangeStatus(OrderStatus.Paid, "Paid");
        order.ChangeStatus(OrderStatus.Processing, "Processing");
        order.ChangeStatus(OrderStatus.Shipped, "Shipped");
        order.ChangeStatus(OrderStatus.Delivered, "Delivered");

        var act = () => order.Cancel("Too late to cancel");
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*Delivered*");
    }

    [Fact]
    public void Order_InvalidStatusTransition_ShouldThrowInvalidOperationException()
    {
        var address = CreateSampleAddress();
        var order = Order.Create(
            orderNumber: "ORD-20261105-0006",
            customerEmail: "test@example.com",
            shippingAddress: address,
            shippingMethodName: "Standard",
            shippingFee: 10m,
            subtotal: 100m,
            discountAmount: 0m,
            taxAmount: 10m,
            totalAmount: 120m);

        order.Cancel("Cancelled");

        // Cannot move from Cancelled to Shipped or Paid
        var act1 = () => order.ChangeStatus(OrderStatus.Shipped);
        act1.Should().Throw<InvalidOperationException>()
            .WithMessage("*Invalid order status transition*");

        var act2 = () => order.ChangeStatus(OrderStatus.Paid);
        act2.Should().Throw<InvalidOperationException>()
            .WithMessage("*Invalid order status transition*");
    }

    [Fact]
    public void Coupon_CalculateDiscount_PercentageAndCapping_ShouldCalculateCorrectly()
    {
        var coupon = Coupon.Create(
            code: "SAVE20",
            discountType: DiscountType.Percentage,
            discountValue: 20m,
            description: "20% off with $30 max",
            minOrderAmount: 50m,
            maxDiscountAmount: 30m,
            usageLimit: 100);

        // Subtotal below minOrderAmount should yield invalid
        coupon.IsValid(40m, DateTime.UtcNow, out var error1).Should().BeFalse();
        error1.Should().Contain("minimum order");

        // Subtotal = 100: 20% = 20.00
        coupon.IsValid(100m, DateTime.UtcNow, out var error2).Should().BeTrue();
        coupon.CalculateDiscount(100m).Should().Be(20.00m);

        // Subtotal = 200: 20% = 40.00, capped at maxDiscountAmount = 30.00
        coupon.CalculateDiscount(200m).Should().Be(30.00m);
    }

    [Fact]
    public void Coupon_RecordUsage_ShouldIncrementTimesUsed()
    {
        var coupon = Coupon.Create(
            code: "ONEOFF",
            discountType: DiscountType.FixedAmount,
            discountValue: 10m,
            usageLimit: 1);

        coupon.TimesUsed.Should().Be(0);
        coupon.IsValid(50m, DateTime.UtcNow, out _).Should().BeTrue();

        coupon.RecordUsage();
        coupon.TimesUsed.Should().Be(1);

        // Now limit is reached
        coupon.IsValid(50m, DateTime.UtcNow, out var error).Should().BeFalse();
        error.Should().Contain("usage limit");
    }
}

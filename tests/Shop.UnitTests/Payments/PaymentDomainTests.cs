using FluentAssertions;
using Shop.Domain.Modules.Orders;
using Shop.Domain.Modules.Payments;
using Xunit;

namespace Shop.UnitTests.Payments;

public class PaymentDomainTests
{
    [Fact]
    public void Payment_Create_ShouldInitializeWithPendingStatus()
    {
        var orderId = Guid.NewGuid();
        var payment = Payment.Create(
            orderId: orderId,
            orderNumber: "ORD-20261105-0010",
            amount: 150.00m,
            currency: "USD",
            providerName: "Fake",
            trackingNumber: "PAY-20261105-0001");

        payment.OrderId.Should().Be(orderId);
        payment.OrderNumber.Should().Be("ORD-20261105-0010");
        payment.Amount.Should().Be(150.00m);
        payment.AmountRefunded.Should().Be(0m);
        payment.Status.Should().Be(PaymentStatus.Pending);
        payment.ProviderName.Should().Be("Fake");
        payment.TrackingNumber.Should().Be("PAY-20261105-0001");
        payment.PaidAtUtc.Should().BeNull();
        payment.Attempts.Should().BeEmpty();
        payment.Transactions.Should().BeEmpty();
    }

    [Fact]
    public void Payment_AddAttempt_ShouldAddAttemptAndSetAuthority()
    {
        var payment = Payment.Create(Guid.NewGuid(), "ORD-1", 100m, "USD", "Fake", "PAY-1");

        var attempt = payment.AddAttempt("Fake", 100m, "AUTH-123", "https://gateway.local/pay");

        payment.Attempts.Should().HaveCount(1);
        payment.AuthorityToken.Should().Be("AUTH-123");
        attempt.AttemptNumber.Should().Be(1);
        attempt.Authority.Should().Be("AUTH-123");
        attempt.Status.Should().Be(PaymentStatus.Pending);
    }

    [Fact]
    public void Payment_MarkAsSucceeded_ShouldUpdateStatusAndMaskedCard_AndBeIdempotent()
    {
        var payment = Payment.Create(Guid.NewGuid(), "ORD-1", 100m, "USD", "Fake", "PAY-1");
        payment.AddAttempt("Fake", 100m, "AUTH-123", "https://gateway.local/pay");

        payment.MarkAsSucceeded("REF-9999", maskedCardNumber: "6037-99**-****-1234", cardHolderName: "Ali Rezaei");

        payment.Status.Should().Be(PaymentStatus.Succeeded);
        payment.ReferenceNumber.Should().Be("REF-9999");
        payment.MaskedCardNumber.Should().Be("6037-99**-****-1234");
        payment.CardHolderName.Should().Be("Ali Rezaei");
        payment.PaidAtUtc.Should().NotBeNull();
        payment.Attempts.First().Status.Should().Be(PaymentStatus.Succeeded);

        // Idempotent repeat call: should not throw and should preserve state
        payment.MarkAsSucceeded("REF-9999", maskedCardNumber: "6037-99**-****-1234");
        payment.Status.Should().Be(PaymentStatus.Succeeded);
    }

    [Fact]
    public void Payment_MarkAsFailed_ShouldUpdateStatusAndAttempt()
    {
        var payment = Payment.Create(Guid.NewGuid(), "ORD-1", 100m, "USD", "Fake", "PAY-1");
        payment.AddAttempt("Fake", 100m, "AUTH-123", "https://gateway.local/pay");

        payment.MarkAsFailed("Insufficient funds on card");

        payment.Status.Should().Be(PaymentStatus.Failed);
        payment.FailureReason.Should().Be("Insufficient funds on card");
        payment.Attempts.First().Status.Should().Be(PaymentStatus.Failed);
        payment.Attempts.First().FailureReason.Should().Be("Insufficient funds on card");
    }

    [Fact]
    public void Payment_ProcessRefund_PartialThenFull_ShouldTransitionStatusAccurately()
    {
        var payment = Payment.Create(Guid.NewGuid(), "ORD-1", 100m, "USD", "Fake", "PAY-1");
        payment.MarkAsSucceeded("REF-1234");

        // Partial refund of 40
        payment.ProcessRefund(40m, "RFND-1", "Customer returned 1 item");
        payment.AmountRefunded.Should().Be(40m);
        payment.Status.Should().Be(PaymentStatus.PartiallyRefunded);
        payment.Transactions.Should().HaveCount(1);
        payment.Transactions.First().Type.Should().Be(PaymentTransactionType.Refund);

        // Remaining refund of 60
        payment.ProcessRefund(60m, "RFND-2", "Customer returned remaining items");
        payment.AmountRefunded.Should().Be(100m);
        payment.Status.Should().Be(PaymentStatus.Refunded);
        payment.Transactions.Should().HaveCount(2);
    }

    [Fact]
    public void Payment_ProcessRefund_ExceedingAmount_ShouldThrowInvalidOperationException()
    {
        var payment = Payment.Create(Guid.NewGuid(), "ORD-1", 100m, "USD", "Fake", "PAY-1");
        payment.MarkAsSucceeded("REF-1234");

        var act = () => payment.ProcessRefund(120m, "RFND-ERR", "Too much");
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*exceeds refundable balance*");
    }

    [Fact]
    public void Order_OrderAddressSnapshot_AndNotes_ShouldWorkCorrectly()
    {
        var address = new OrderAddressSnapshot(
            fullName: "Ahmad Moradi",
            streetLine1: "Valiasr Ave",
            city: "Tehran",
            postalCode: "1111111111",
            country: "Iran",
            phoneNumber: "09121234567");

        var order = Order.Create(
            orderNumber: "ORD-TEST-01",
            customerEmail: "ahmad@example.com",
            shippingAddress: address,
            shippingMethodName: "Standard Post",
            shippingFee: 10m,
            subtotal: 100m,
            discountAmount: 0m,
            taxAmount: 10m,
            totalAmount: 120m);

        order.ShippingAddress.FullName.Should().Be("Ahmad Moradi");
        order.ShippingAddress.City.Should().Be("Tehran");

        // Notes
        var note = order.AddNote("Customer requested evening delivery", isCustomerVisible: true, createdBy: "Customer");
        order.OrderNotes.Should().HaveCount(1);
        note.Note.Should().Be("Customer requested evening delivery");
        note.IsCustomerVisible.Should().BeTrue();

        // Mark as paid
        order.MarkAsPaid("REF-123", "Gateway");
        order.Status.Should().Be(OrderStatus.Paid);

        // Cancel with cancellation snapshot
        var act = () => order.Cancel("User cancellation", "Admin", refundRequired: true);
        act.Should().NotThrow();
        order.Status.Should().Be(OrderStatus.Cancelled);
        order.Cancellation.Should().NotBeNull();
        order.Cancellation!.Reason.Should().Be("User cancellation");
        order.Cancellation!.RefundRequired.Should().BeTrue();
    }
}

using Shop.Domain.Common;

namespace Shop.Domain.Modules.Payments;

public class Payment : AggregateRoot<Guid>, IAuditableEntity, ISoftDeletable
{
    public Guid OrderId { get; private set; }
    public string OrderNumber { get; private set; } = string.Empty;
    public decimal Amount { get; private set; }
    public decimal AmountRefunded { get; private set; } = 0m;
    public string Currency { get; private set; } = "USD";
    public PaymentStatus Status { get; private set; } = PaymentStatus.Pending;
    public string ProviderName { get; private set; } = string.Empty;
    public string TrackingNumber { get; private set; } = string.Empty;
    public string? ReferenceNumber { get; private set; }
    public string? AuthorityToken { get; private set; }
    public string? MaskedCardNumber { get; private set; }
    public string? CardHolderName { get; private set; }
    public string? FailureReason { get; private set; }
    public DateTime? PaidAtUtc { get; private set; }

    // Navigations
    private readonly List<PaymentAttempt> _attempts = new();
    public IReadOnlyCollection<PaymentAttempt> Attempts => _attempts;

    private readonly List<PaymentTransaction> _transactions = new();
    public IReadOnlyCollection<PaymentTransaction> Transactions => _transactions;

    // Auditing
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public string? CreatedBy { get; set; }
    public DateTime? LastModifiedAtUtc { get; set; }
    public string? LastModifiedBy { get; set; }

    // Soft delete
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAtUtc { get; set; }
    public string? DeletedBy { get; set; }

    private Payment() { }

    public static Payment Create(
        Guid orderId,
        string orderNumber,
        decimal amount,
        string currency,
        string providerName,
        string trackingNumber)
    {
        if (orderId == Guid.Empty) throw new ArgumentException("OrderId is required.", nameof(orderId));
        if (string.IsNullOrWhiteSpace(orderNumber)) throw new ArgumentException("OrderNumber is required.", nameof(orderNumber));
        if (amount <= 0) throw new ArgumentException("Payment amount must be greater than zero.", nameof(amount));
        if (string.IsNullOrWhiteSpace(providerName)) throw new ArgumentException("ProviderName is required.", nameof(providerName));
        if (string.IsNullOrWhiteSpace(trackingNumber)) throw new ArgumentException("TrackingNumber is required.", nameof(trackingNumber));

        return new Payment
        {
            Id = Guid.NewGuid(),
            OrderId = orderId,
            OrderNumber = orderNumber.Trim().ToUpperInvariant(),
            Amount = Math.Round(amount, 2, MidpointRounding.AwayFromZero),
            AmountRefunded = 0m,
            Currency = string.IsNullOrWhiteSpace(currency) ? "USD" : currency.Trim().ToUpperInvariant(),
            Status = PaymentStatus.Pending,
            ProviderName = providerName.Trim(),
            TrackingNumber = trackingNumber.Trim().ToUpperInvariant(),
            CreatedAtUtc = DateTime.UtcNow
        };
    }

    public PaymentAttempt AddAttempt(
        string providerName,
        decimal amount,
        string? authority = null,
        string? redirectUrl = null)
    {
        var attemptNumber = _attempts.Count + 1;
        var attempt = new PaymentAttempt(
            Guid.NewGuid(),
            Id,
            attemptNumber,
            providerName,
            amount,
            authority,
            redirectUrl);

        _attempts.Add(attempt);
        if (!string.IsNullOrWhiteSpace(authority))
        {
            AuthorityToken = authority.Trim();
        }

        LastModifiedAtUtc = DateTime.UtcNow;
        return attempt;
    }

    public PaymentTransaction RecordTransaction(
        PaymentTransactionType type,
        PaymentTransactionStatus status,
        decimal amount,
        string? providerTransactionId = null,
        string? referenceNumber = null,
        string? rawResponse = null,
        string? errorMessage = null)
    {
        var transaction = new PaymentTransaction(
            Guid.NewGuid(),
            Id,
            type,
            status,
            amount,
            providerTransactionId,
            referenceNumber,
            rawResponse,
            errorMessage);

        _transactions.Add(transaction);
        LastModifiedAtUtc = DateTime.UtcNow;
        return transaction;
    }

    public void MarkAsSucceeded(
        string referenceNumber,
        string? maskedCardNumber = null,
        string? cardHolderName = null,
        string? authority = null)
    {
        if (Status == PaymentStatus.Succeeded) return; // Idempotent check

        Status = PaymentStatus.Succeeded;
        ReferenceNumber = referenceNumber.Trim();
        MaskedCardNumber = maskedCardNumber?.Trim();
        CardHolderName = cardHolderName?.Trim();
        if (!string.IsNullOrWhiteSpace(authority))
        {
            AuthorityToken = authority.Trim();
        }
        PaidAtUtc = DateTime.UtcNow;
        FailureReason = null;
        LastModifiedAtUtc = DateTime.UtcNow;

        var latestAttempt = _attempts.LastOrDefault(a => a.Status == PaymentStatus.Pending);
        latestAttempt?.MarkCompleted(PaymentStatus.Succeeded);
    }

    public void MarkAsFailed(string reason)
    {
        if (Status == PaymentStatus.Succeeded)
        {
            throw new InvalidOperationException("Cannot fail a payment that has already succeeded.");
        }

        Status = PaymentStatus.Failed;
        FailureReason = reason.Trim();
        LastModifiedAtUtc = DateTime.UtcNow;

        var latestAttempt = _attempts.LastOrDefault(a => a.Status == PaymentStatus.Pending);
        latestAttempt?.MarkCompleted(PaymentStatus.Failed, reason);
    }

    public void MarkAsCancelled(string reason)
    {
        if (Status == PaymentStatus.Succeeded)
        {
            throw new InvalidOperationException("Cannot cancel a payment that has already succeeded.");
        }

        Status = PaymentStatus.Cancelled;
        FailureReason = reason.Trim();
        LastModifiedAtUtc = DateTime.UtcNow;

        var latestAttempt = _attempts.LastOrDefault(a => a.Status == PaymentStatus.Pending);
        latestAttempt?.MarkCompleted(PaymentStatus.Cancelled, reason);
    }

    public void ProcessRefund(decimal refundAmount, string? refundReference, string reason)
    {
        if (Status != PaymentStatus.Succeeded && Status != PaymentStatus.PartiallyRefunded)
        {
            throw new InvalidOperationException("Can only refund payments that have succeeded.");
        }

        if (refundAmount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(refundAmount), "Refund amount must be greater than zero.");
        }

        var remainingRefundable = Amount - AmountRefunded;
        if (refundAmount > remainingRefundable)
        {
            throw new InvalidOperationException($"Refund amount ({refundAmount}) exceeds refundable balance ({remainingRefundable}).");
        }

        AmountRefunded = Math.Round(AmountRefunded + refundAmount, 2, MidpointRounding.AwayFromZero);
        Status = AmountRefunded >= Amount ? PaymentStatus.Refunded : PaymentStatus.PartiallyRefunded;
        LastModifiedAtUtc = DateTime.UtcNow;

        RecordTransaction(
            PaymentTransactionType.Refund,
            PaymentTransactionStatus.Success,
            refundAmount,
            referenceNumber: refundReference,
            errorMessage: reason);
    }
}

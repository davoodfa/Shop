using Shop.Domain.Common;

namespace Shop.Domain.Modules.Payments;

public class PaymentAttempt : Entity<Guid>, ISoftDeletable
{
    public Guid PaymentId { get; private set; }
    public int AttemptNumber { get; private set; }
    public string ProviderName { get; private set; } = string.Empty;
    public string? Authority { get; private set; }
    public string? RedirectUrl { get; private set; }
    public decimal Amount { get; private set; }
    public PaymentStatus Status { get; private set; } = PaymentStatus.Pending;
    public string? FailureReason { get; private set; }
    public DateTime CreatedAtUtc { get; private set; } = DateTime.UtcNow;
    public DateTime? CompletedAtUtc { get; private set; }

    // Soft delete
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAtUtc { get; set; }
    public string? DeletedBy { get; set; }

    public Payment Payment { get; private set; } = null!;

    private PaymentAttempt() { }

    public PaymentAttempt(
        Guid id,
        Guid paymentId,
        int attemptNumber,
        string providerName,
        decimal amount,
        string? authority = null,
        string? redirectUrl = null) : base(id)
    {
        if (string.IsNullOrWhiteSpace(providerName))
            throw new ArgumentException("Provider name is required.", nameof(providerName));

        PaymentId = paymentId;
        AttemptNumber = attemptNumber;
        ProviderName = providerName.Trim();
        Amount = Math.Round(amount, 2, MidpointRounding.AwayFromZero);
        Authority = authority?.Trim();
        RedirectUrl = redirectUrl?.Trim();
        Status = PaymentStatus.Pending;
        CreatedAtUtc = DateTime.UtcNow;
    }

    public void MarkCompleted(PaymentStatus status, string? failureReason = null)
    {
        Status = status;
        FailureReason = failureReason?.Trim();
        CompletedAtUtc = DateTime.UtcNow;
    }
}

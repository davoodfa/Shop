using Shop.Domain.Common;

namespace Shop.Domain.Modules.Payments;

public class PaymentTransaction : Entity<Guid>, ISoftDeletable
{
    public Guid PaymentId { get; private set; }
    public PaymentTransactionType Type { get; private set; }
    public PaymentTransactionStatus Status { get; private set; }
    public decimal Amount { get; private set; }
    public string? ProviderTransactionId { get; private set; }
    public string? ReferenceNumber { get; private set; }
    public string? RawResponse { get; private set; }
    public string? ErrorMessage { get; private set; }
    public DateTime CreatedAtUtc { get; private set; } = DateTime.UtcNow;

    // Soft delete
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAtUtc { get; set; }
    public string? DeletedBy { get; set; }

    public Payment Payment { get; private set; } = null!;

    private PaymentTransaction() { }

    public PaymentTransaction(
        Guid id,
        Guid paymentId,
        PaymentTransactionType type,
        PaymentTransactionStatus status,
        decimal amount,
        string? providerTransactionId = null,
        string? referenceNumber = null,
        string? rawResponse = null,
        string? errorMessage = null) : base(id)
    {
        PaymentId = paymentId;
        Type = type;
        Status = status;
        Amount = Math.Round(amount, 2, MidpointRounding.AwayFromZero);
        ProviderTransactionId = providerTransactionId?.Trim();
        ReferenceNumber = referenceNumber?.Trim();
        RawResponse = rawResponse;
        ErrorMessage = errorMessage?.Trim();
        CreatedAtUtc = DateTime.UtcNow;
    }
}

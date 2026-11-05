using Shop.Domain.Common;

namespace Shop.Domain.Modules.Orders;

public class OrderCancellation : ValueObject
{
    public string Reason { get; private set; } = string.Empty;
    public DateTime CancelledAtUtc { get; private set; } = DateTime.UtcNow;
    public string? CancelledBy { get; private set; }
    public bool RefundRequired { get; private set; }

    private OrderCancellation() { }

    public OrderCancellation(string reason, DateTime cancelledAtUtc, string? cancelledBy = null, bool refundRequired = false)
    {
        if (string.IsNullOrWhiteSpace(reason))
            throw new ArgumentException("Cancellation reason is required.", nameof(reason));

        Reason = reason.Trim();
        CancelledAtUtc = cancelledAtUtc;
        CancelledBy = cancelledBy?.Trim();
        RefundRequired = refundRequired;
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Reason;
        yield return CancelledAtUtc;
        yield return CancelledBy;
        yield return RefundRequired;
    }
}

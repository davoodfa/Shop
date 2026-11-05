using Shop.Domain.Common;

namespace Shop.Domain.Modules.Orders;

public class OrderNote : Entity<Guid>, ISoftDeletable
{
    public Guid OrderId { get; private set; }
    public string Note { get; private set; } = string.Empty;
    public bool IsCustomerVisible { get; private set; }
    public DateTime CreatedAtUtc { get; private set; } = DateTime.UtcNow;
    public string? CreatedBy { get; private set; }

    // Soft delete
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAtUtc { get; set; }
    public string? DeletedBy { get; set; }

    public Order Order { get; private set; } = null!;

    private OrderNote() { }

    public OrderNote(
        Guid id,
        Guid orderId,
        string note,
        bool isCustomerVisible,
        string? createdBy = null) : base(id)
    {
        if (string.IsNullOrWhiteSpace(note))
            throw new ArgumentException("Note text is required.", nameof(note));

        OrderId = orderId;
        Note = note.Trim();
        IsCustomerVisible = isCustomerVisible;
        CreatedAtUtc = DateTime.UtcNow;
        CreatedBy = createdBy?.Trim();
    }
}

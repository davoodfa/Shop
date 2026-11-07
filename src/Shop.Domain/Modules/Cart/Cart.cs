using Shop.Domain.Common;

namespace Shop.Domain.Modules.Cart;

public class Cart : Entity<Guid>, IAuditableEntity
{
    public Guid? CustomerId { get; private set; }
    public Guid? GuestId { get; private set; }
    public string? CouponCode { get; private set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public string? CreatedBy { get; set; }
    public DateTime? LastModifiedAtUtc { get; set; }
    public string? LastModifiedBy { get; set; }
    public DateTime LastActivityUtc { get; private set; } = DateTime.UtcNow;

    private readonly List<CartItem> _items = new();
    public IReadOnlyCollection<CartItem> Items => _items;

    private Cart() { }

    public static Cart Create(Guid? customerId = null, Guid? guestId = null)
    {
        if (customerId == null && guestId == null)
        {
            throw new ArgumentException("A cart must be associated with either a customer or a guest ID.");
        }

        return new Cart
        {
            Id = Guid.NewGuid(),
            CustomerId = customerId,
            GuestId = guestId,
            CreatedAtUtc = DateTime.UtcNow,
            LastActivityUtc = DateTime.UtcNow
        };
    }

    public CartItem AddItem(Guid productVariantId, int quantity = 1)
    {
        if (quantity <= 0) throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity must be greater than zero.");

        var existing = _items.FirstOrDefault(i => i.ProductVariantId == productVariantId);
        if (existing is not null)
        {
            existing.SetQuantity(existing.Quantity + quantity);
            LastActivityUtc = DateTime.UtcNow;
            LastModifiedAtUtc = DateTime.UtcNow;
            return existing;
        }

        var item = new CartItem(Guid.NewGuid(), Id, productVariantId, quantity);
        _items.Add(item);
        LastActivityUtc = DateTime.UtcNow;
        LastModifiedAtUtc = DateTime.UtcNow;
        return item;
    }

    public void UpdateItemQuantity(Guid itemOrVariantId, int quantity)
    {
        var existing = _items.FirstOrDefault(i => i.Id == itemOrVariantId || i.ProductVariantId == itemOrVariantId);
        if (existing is null) return;

        if (quantity <= 0)
        {
            _items.Remove(existing);
        }
        else
        {
            existing.SetQuantity(quantity);
        }

        LastActivityUtc = DateTime.UtcNow;
        LastModifiedAtUtc = DateTime.UtcNow;
    }

    public void RemoveItem(Guid itemOrVariantId)
    {
        var existing = _items.FirstOrDefault(i => i.Id == itemOrVariantId || i.ProductVariantId == itemOrVariantId);
        if (existing is not null)
        {
            _items.Remove(existing);
            LastActivityUtc = DateTime.UtcNow;
            LastModifiedAtUtc = DateTime.UtcNow;
        }
    }

    public void ApplyCoupon(string couponCode)
    {
        if (string.IsNullOrWhiteSpace(couponCode))
        {
            CouponCode = null;
        }
        else
        {
            CouponCode = couponCode.Trim().ToUpperInvariant();
        }

        LastActivityUtc = DateTime.UtcNow;
        LastModifiedAtUtc = DateTime.UtcNow;
    }

    public void RemoveCoupon()
    {
        CouponCode = null;
        LastActivityUtc = DateTime.UtcNow;
        LastModifiedAtUtc = DateTime.UtcNow;
    }

    public void AssociateWithCustomer(Guid customerId)
    {
        CustomerId = customerId;
        GuestId = null;
        LastActivityUtc = DateTime.UtcNow;
        LastModifiedAtUtc = DateTime.UtcNow;
    }

    public void MergeWith(Cart otherCart)
    {
        foreach (var item in otherCart.Items)
        {
            AddItem(item.ProductVariantId, item.Quantity);
        }

        if (string.IsNullOrWhiteSpace(CouponCode) && !string.IsNullOrWhiteSpace(otherCart.CouponCode))
        {
            CouponCode = otherCart.CouponCode;
        }

        LastActivityUtc = DateTime.UtcNow;
        LastModifiedAtUtc = DateTime.UtcNow;
    }

    public void Clear()
    {
        _items.Clear();
        CouponCode = null;
        LastActivityUtc = DateTime.UtcNow;
        LastModifiedAtUtc = DateTime.UtcNow;
    }
}

public class CartItem : Entity<Guid>
{
    public Guid CartId { get; private set; }
    public Guid ProductVariantId { get; private set; }
    public int Quantity { get; private set; }
    public DateTime CreatedAtUtc { get; private set; } = DateTime.UtcNow;
    public DateTime? UpdatedAtUtc { get; private set; }

    public Cart Cart { get; private set; } = null!;

    private CartItem() { }

    public CartItem(Guid id, Guid cartId, Guid productVariantId, int quantity) : base(id)
    {
        if (quantity <= 0) throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity must be greater than zero.");

        CartId = cartId;
        ProductVariantId = productVariantId;
        Quantity = quantity;
        CreatedAtUtc = DateTime.UtcNow;
    }

    public void SetQuantity(int quantity)
    {
        if (quantity <= 0) throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity must be greater than zero.");
        Quantity = quantity;
        UpdatedAtUtc = DateTime.UtcNow;
    }
}

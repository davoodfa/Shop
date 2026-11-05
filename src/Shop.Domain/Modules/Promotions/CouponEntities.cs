using Shop.Domain.Common;

namespace Shop.Domain.Modules.Promotions;

public class CouponUsage : Entity<Guid>, ISoftDeletable
{
    public Guid CouponId { get; private set; }
    public Guid? CustomerId { get; private set; }
    public Guid OrderId { get; private set; }
    public decimal DiscountApplied { get; private set; }
    public DateTime UsedAtUtc { get; private set; } = DateTime.UtcNow;

    // Soft delete
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAtUtc { get; set; }
    public string? DeletedBy { get; set; }

    public Coupon Coupon { get; private set; } = null!;

    private CouponUsage() { }

    public CouponUsage(
        Guid id,
        Guid couponId,
        Guid? customerId,
        Guid orderId,
        decimal discountApplied) : base(id)
    {
        CouponId = couponId;
        CustomerId = customerId;
        OrderId = orderId;
        DiscountApplied = Math.Round(discountApplied, 2, MidpointRounding.AwayFromZero);
        UsedAtUtc = DateTime.UtcNow;
    }
}

public class CouponProduct : Entity<Guid>, ISoftDeletable
{
    public Guid CouponId { get; private set; }
    public Guid ProductId { get; private set; }

    // Soft delete
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAtUtc { get; set; }
    public string? DeletedBy { get; set; }

    public Coupon Coupon { get; private set; } = null!;

    private CouponProduct() { }

    public CouponProduct(Guid couponId, Guid productId)
    {
        Id = Guid.NewGuid();
        CouponId = couponId;
        ProductId = productId;
    }
}

public class CouponCategory : Entity<Guid>, ISoftDeletable
{
    public Guid CouponId { get; private set; }
    public Guid CategoryId { get; private set; }

    // Soft delete
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAtUtc { get; set; }
    public string? DeletedBy { get; set; }

    public Coupon Coupon { get; private set; } = null!;

    private CouponCategory() { }

    public CouponCategory(Guid couponId, Guid categoryId)
    {
        Id = Guid.NewGuid();
        CouponId = couponId;
        CategoryId = categoryId;
    }
}

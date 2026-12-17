using System.Text.Json.Serialization;

namespace Shop.Application.Modules.Cart;

public record CartDto(
    Guid Id,
    Guid? CustomerId,
    Guid? GuestId,
    string? CouponCode,
    decimal Subtotal,
    decimal DiscountAmount,
    decimal Total,
    IReadOnlyList<CartItemDetailDto> Items)
{
    public decimal FinalTotal => Total;
    public int ItemsCount => Items?.Sum(i => i.Quantity) ?? 0;
}

public record CartItemDetailDto(
    Guid Id,
    Guid ProductVariantId,
    string ProductName,
    string Sku,
    string? MainImageUrl,
    decimal BasePrice,
    decimal? SalePrice,
    decimal DiscountPerUnit,
    decimal FinalUnitPrice,
    int Quantity,
    decimal LineTotal,
    bool IsInStock,
    int AvailableStock,
    Guid? ProductId = null,
    string? ProductSlug = null);

public class AddItemToCartRequestDto
{
    public Guid ProductVariantId { get; set; }
    public Guid? VariantId { set => ProductVariantId = (value.HasValue && value.Value != Guid.Empty) ? value.Value : ProductVariantId; }
    public int Quantity { get; set; } = 1;
    public Guid? GuestId { get; set; }

    [JsonConstructor]
    public AddItemToCartRequestDto() { }

    public AddItemToCartRequestDto(Guid ProductVariantId, int Quantity = 1, Guid? GuestId = null)
    {
        this.ProductVariantId = ProductVariantId;
        this.Quantity = Quantity;
        this.GuestId = GuestId;
    }
}

public record UpdateCartItemQuantityRequestDto(
    int Quantity,
    Guid? GuestId = null);

public class ApplyCouponRequestDto
{
    public string CouponCode { get; set; } = string.Empty;
    public string? Code { set => CouponCode = !string.IsNullOrWhiteSpace(value) ? value : CouponCode; }
    public Guid? GuestId { get; set; }

    [JsonConstructor]
    public ApplyCouponRequestDto() { }

    public ApplyCouponRequestDto(string CouponCode, Guid? GuestId = null)
    {
        this.CouponCode = CouponCode;
        this.GuestId = GuestId;
    }
}

public record MergeCartRequestDto(
    Guid GuestId);

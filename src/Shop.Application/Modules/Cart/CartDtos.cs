namespace Shop.Application.Modules.Cart;

public record CartDto(
    Guid Id,
    Guid? CustomerId,
    Guid? GuestId,
    string? CouponCode,
    decimal Subtotal,
    decimal DiscountAmount,
    decimal Total,
    IReadOnlyList<CartItemDetailDto> Items);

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
    int AvailableStock);

public record AddItemToCartRequestDto(
    Guid ProductVariantId,
    int Quantity = 1,
    Guid? GuestId = null);

public record UpdateCartItemQuantityRequestDto(
    int Quantity,
    Guid? GuestId = null);

public record ApplyCouponRequestDto(
    string CouponCode,
    Guid? GuestId = null);

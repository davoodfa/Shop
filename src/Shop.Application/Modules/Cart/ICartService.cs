using Shop.Application.Common;

namespace Shop.Application.Modules.Cart;

public interface ICartService
{
    Task<Result<CartDto>> GetCartAsync(Guid? customerId, Guid? guestId, CancellationToken cancellationToken = default);
    Task<Result<CartDto>> AddItemAsync(Guid? customerId, AddItemToCartRequestDto request, CancellationToken cancellationToken = default);
    Task<Result<CartDto>> UpdateItemQuantityAsync(Guid? customerId, Guid productVariantId, UpdateCartItemQuantityRequestDto request, CancellationToken cancellationToken = default);
    Task<Result<CartDto>> RemoveItemAsync(Guid? customerId, Guid productVariantId, Guid? guestId = null, CancellationToken cancellationToken = default);
    Task<Result<CartDto>> ApplyCouponAsync(Guid? customerId, ApplyCouponRequestDto request, CancellationToken cancellationToken = default);
    Task<Result<CartDto>> RemoveCouponAsync(Guid? customerId, Guid? guestId = null, CancellationToken cancellationToken = default);
    Task<Result<CartDto>> MergeGuestCartAsync(Guid customerId, Guid guestId, CancellationToken cancellationToken = default);
    Task<Result> ClearCartAsync(Guid? customerId, Guid? guestId, CancellationToken cancellationToken = default);
}

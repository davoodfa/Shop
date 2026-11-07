using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shop.Api.Common;
using Shop.Application.Common;
using Shop.Application.Modules.Cart;

namespace Shop.Api.Controllers.Storefront;

[AllowAnonymous]
[Route("api/v1/storefront/cart")]
public class StorefrontCartController : ApiController
{
    private readonly ICartService _cartService;
    private readonly ICurrentUserService _currentUserService;
    private readonly IValidator<AddItemToCartRequestDto> _addItemValidator;
    private readonly IValidator<UpdateCartItemQuantityRequestDto> _updateQuantityValidator;
    private readonly IValidator<ApplyCouponRequestDto> _couponValidator;

    public StorefrontCartController(
        ICartService cartService,
        ICurrentUserService currentUserService,
        IValidator<AddItemToCartRequestDto> addItemValidator,
        IValidator<UpdateCartItemQuantityRequestDto> updateQuantityValidator,
        IValidator<ApplyCouponRequestDto> couponValidator)
    {
        _cartService = cartService;
        _currentUserService = currentUserService;
        _addItemValidator = addItemValidator;
        _updateQuantityValidator = updateQuantityValidator;
        _couponValidator = couponValidator;
    }

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<CartDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult> GetCart([FromQuery] Guid? guestId, CancellationToken cancellationToken)
    {
        var customerId = _currentUserService.UserId;
        var result = await _cartService.GetCartAsync(customerId, guestId, cancellationToken);
        return HandleResult(result);
    }

    [HttpPost("items")]
    [ProducesResponseType(typeof(ApiResponse<CartDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> AddItem([FromBody] AddItemToCartRequestDto request, CancellationToken cancellationToken)
    {
        var validation = await _addItemValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            var firstError = validation.Errors[0];
            return HandleResult(Result.Failure(Error.Validation(firstError.PropertyName, firstError.ErrorMessage)));
        }

        var customerId = _currentUserService.UserId;
        var result = await _cartService.AddItemAsync(customerId, request, cancellationToken);
        return HandleResult(result);
    }

    [HttpPut("items/{variantId:guid}")]
    [ProducesResponseType(typeof(ApiResponse<CartDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult> UpdateItemQuantity(
        Guid variantId,
        [FromBody] UpdateCartItemQuantityRequestDto request,
        CancellationToken cancellationToken)
    {
        var validation = await _updateQuantityValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            var firstError = validation.Errors[0];
            return HandleResult(Result.Failure(Error.Validation(firstError.PropertyName, firstError.ErrorMessage)));
        }

        var customerId = _currentUserService.UserId;
        var result = await _cartService.UpdateItemQuantityAsync(customerId, variantId, request, cancellationToken);
        return HandleResult(result);
    }

    [HttpDelete("items/{variantId:guid}")]
    [ProducesResponseType(typeof(ApiResponse<CartDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult> RemoveItem(
        Guid variantId,
        [FromQuery] Guid? guestId,
        CancellationToken cancellationToken)
    {
        var customerId = _currentUserService.UserId;
        var result = await _cartService.RemoveItemAsync(customerId, variantId, guestId, cancellationToken);
        return HandleResult(result);
    }

    [HttpPost("coupon")]
    [ProducesResponseType(typeof(ApiResponse<CartDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult> ApplyCoupon([FromBody] ApplyCouponRequestDto request, CancellationToken cancellationToken)
    {
        var validation = await _couponValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            var firstError = validation.Errors[0];
            return HandleResult(Result.Failure(Error.Validation(firstError.PropertyName, firstError.ErrorMessage)));
        }

        var customerId = _currentUserService.UserId;
        var result = await _cartService.ApplyCouponAsync(customerId, request, cancellationToken);
        return HandleResult(result);
    }

    [HttpDelete("coupon")]
    [ProducesResponseType(typeof(ApiResponse<CartDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult> RemoveCoupon([FromQuery] Guid? guestId, CancellationToken cancellationToken)
    {
        var customerId = _currentUserService.UserId;
        var result = await _cartService.RemoveCouponAsync(customerId, guestId, cancellationToken);
        return HandleResult(result);
    }

    [HttpPost("merge")]
    [ProducesResponseType(typeof(ApiResponse<CartDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult> MergeCart([FromBody] MergeCartRequestDto request, CancellationToken cancellationToken)
    {
        var customerId = _currentUserService.UserId;
        if (!customerId.HasValue)
        {
            return HandleResult(Result.Failure<CartDto>(Error.Unauthorized("Cart.Unauthorized", "User must be authenticated to merge a guest cart.")));
        }

        var result = await _cartService.MergeGuestCartAsync(customerId.Value, request.GuestId, cancellationToken);
        return HandleResult(result);
    }

    [HttpDelete]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    public async Task<ActionResult> ClearCart([FromQuery] Guid? guestId, CancellationToken cancellationToken)
    {
        var customerId = _currentUserService.UserId;
        var result = await _cartService.ClearCartAsync(customerId, guestId, cancellationToken);
        return HandleResult(result);
    }
}

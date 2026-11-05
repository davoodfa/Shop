using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shop.Api.Common;
using Shop.Application.Common;
using Shop.Application.Modules.Checkout;

namespace Shop.Api.Controllers.Storefront;

[AllowAnonymous]
[Route("api/v1/storefront/checkout")]
public class StorefrontCheckoutController : ApiController
{
    private readonly ICheckoutService _checkoutService;
    private readonly ICurrentUserService _currentUserService;
    private readonly IValidator<CreateOrderRequestDto> _createOrderValidator;

    public StorefrontCheckoutController(
        ICheckoutService checkoutService,
        ICurrentUserService currentUserService,
        IValidator<CreateOrderRequestDto> createOrderValidator)
    {
        _checkoutService = checkoutService;
        _currentUserService = currentUserService;
        _createOrderValidator = createOrderValidator;
    }

    [HttpPost("estimate")]
    [ProducesResponseType(typeof(ApiResponse<CheckoutEstimateDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult> Estimate([FromBody] CheckoutEstimateRequestDto request, CancellationToken cancellationToken)
    {
        var customerId = _currentUserService.UserId;
        var result = await _checkoutService.EstimateCheckoutAsync(customerId, request, cancellationToken);
        return HandleResult(result);
    }

    [HttpPost("order")]
    [ProducesResponseType(typeof(ApiResponse<OrderConfirmationDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult> CreateOrder([FromBody] CreateOrderRequestDto request, CancellationToken cancellationToken)
    {
        var validation = await _createOrderValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            var firstError = validation.Errors[0];
            return HandleResult(Result.Failure(Error.Validation(firstError.PropertyName, firstError.ErrorMessage)));
        }

        var customerId = _currentUserService.UserId;
        var result = await _checkoutService.CreateOrderFromCartAsync(customerId, request, cancellationToken);
        return HandleResult(result);
    }
}

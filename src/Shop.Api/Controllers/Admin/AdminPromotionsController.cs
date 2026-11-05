using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shop.Api.Common;
using Shop.Application.Common;
using Shop.Application.Modules.Promotions;
using Shop.Domain.Modules.Identity;
using Shop.Infrastructure.Authentication;

namespace Shop.Api.Controllers.Admin;

[Authorize]
[Route("api/v1/admin/promotions/coupons")]
public class AdminPromotionsController : ApiController
{
    private readonly IPromotionService _promotionService;
    private readonly IValidator<CreateCouponRequestDto> _createValidator;
    private readonly IValidator<UpdateCouponRequestDto> _updateValidator;

    public AdminPromotionsController(
        IPromotionService promotionService,
        IValidator<CreateCouponRequestDto> createValidator,
        IValidator<UpdateCouponRequestDto> updateValidator)
    {
        _promotionService = promotionService;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
    }

    [HttpGet]
    [HasPermission(Permissions.Promotions.Manage)]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<CouponDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult> GetAllCoupons(CancellationToken cancellationToken)
    {
        var result = await _promotionService.GetAllCouponsAsync(cancellationToken);
        return HandleResult(result);
    }

    [HttpGet("{id:guid}")]
    [HasPermission(Permissions.Promotions.Manage)]
    [ProducesResponseType(typeof(ApiResponse<CouponDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> GetCouponById(Guid id, CancellationToken cancellationToken)
    {
        var result = await _promotionService.GetCouponByIdAsync(id, cancellationToken);
        return HandleResult(result);
    }

    [HttpPost]
    [HasPermission(Permissions.Promotions.Manage)]
    [ProducesResponseType(typeof(ApiResponse<CouponDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult> CreateCoupon([FromBody] CreateCouponRequestDto request, CancellationToken cancellationToken)
    {
        var validation = await _createValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return HandleResult(Result.Failure(Error.Validation("Validation.Failed", validation.Errors[0].ErrorMessage)));
        }

        var result = await _promotionService.CreateCouponAsync(request, cancellationToken);
        return HandleResult(result);
    }

    [HttpPut("{id:guid}")]
    [HasPermission(Permissions.Promotions.Manage)]
    [ProducesResponseType(typeof(ApiResponse<CouponDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> UpdateCoupon(Guid id, [FromBody] UpdateCouponRequestDto request, CancellationToken cancellationToken)
    {
        var validation = await _updateValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return HandleResult(Result.Failure(Error.Validation("Validation.Failed", validation.Errors[0].ErrorMessage)));
        }

        var result = await _promotionService.UpdateCouponAsync(id, request, cancellationToken);
        return HandleResult(result);
    }

    [HttpDelete("{id:guid}")]
    [HasPermission(Permissions.Promotions.Manage)]
    [ProducesResponseType(typeof(ApiResponse<string>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> DeleteCoupon(Guid id, CancellationToken cancellationToken)
    {
        var result = await _promotionService.DeleteCouponAsync(id, cancellationToken);
        return HandleResult(result);
    }
}

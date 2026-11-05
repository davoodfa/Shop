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
[Route("api/v1/admin/promotions/campaigns")]
public class AdminCampaignsController : ApiController
{
    private readonly IPromotionService _promotionService;
    private readonly IValidator<CreatePromotionCampaignRequestDto> _createValidator;
    private readonly IValidator<UpdatePromotionCampaignRequestDto> _updateValidator;

    public AdminCampaignsController(
        IPromotionService promotionService,
        IValidator<CreatePromotionCampaignRequestDto> createValidator,
        IValidator<UpdatePromotionCampaignRequestDto> updateValidator)
    {
        _promotionService = promotionService;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
    }

    [HttpGet]
    [HasPermission(Permissions.Promotions.Manage)]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<PromotionCampaignDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult> GetCampaigns([FromQuery] bool includeInactive = true, CancellationToken cancellationToken = default)
    {
        var result = await _promotionService.GetCampaignsAsync(includeInactive, cancellationToken);
        return HandleResult(result);
    }

    [HttpGet("{id:guid}")]
    [HasPermission(Permissions.Promotions.Manage)]
    [ProducesResponseType(typeof(ApiResponse<PromotionCampaignDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> GetCampaignById(Guid id, CancellationToken cancellationToken)
    {
        var result = await _promotionService.GetCampaignByIdAsync(id, cancellationToken);
        return HandleResult(result);
    }

    [HttpPost]
    [HasPermission(Permissions.Promotions.Manage)]
    [ProducesResponseType(typeof(ApiResponse<PromotionCampaignDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult> CreateCampaign([FromBody] CreatePromotionCampaignRequestDto request, CancellationToken cancellationToken)
    {
        var validation = await _createValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            var firstError = validation.Errors[0];
            return HandleResult(Result.Failure(Error.Validation(firstError.PropertyName, firstError.ErrorMessage)));
        }

        var result = await _promotionService.CreateCampaignAsync(request, cancellationToken);
        return HandleResult(result);
    }

    [HttpPut("{id:guid}")]
    [HasPermission(Permissions.Promotions.Manage)]
    [ProducesResponseType(typeof(ApiResponse<PromotionCampaignDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> UpdateCampaign(Guid id, [FromBody] UpdatePromotionCampaignRequestDto request, CancellationToken cancellationToken)
    {
        var validation = await _updateValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            var firstError = validation.Errors[0];
            return HandleResult(Result.Failure(Error.Validation(firstError.PropertyName, firstError.ErrorMessage)));
        }

        var result = await _promotionService.UpdateCampaignAsync(id, request, cancellationToken);
        return HandleResult(result);
    }

    [HttpDelete("{id:guid}")]
    [HasPermission(Permissions.Promotions.Manage)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> DeleteCampaign(Guid id, CancellationToken cancellationToken)
    {
        var result = await _promotionService.DeleteCampaignAsync(id, cancellationToken);
        return HandleResult(result);
    }
}

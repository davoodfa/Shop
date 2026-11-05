using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shop.Api.Common;
using Shop.Application.Common;
using Shop.Application.Modules.Pricing;
using Shop.Domain.Modules.Identity;
using Shop.Infrastructure.Authentication;

namespace Shop.Api.Controllers.Admin;

[Authorize]
[Route("api/v1/admin/pricing")]
public class AdminPricingController : ApiController
{
    private readonly IPricingService _pricingService;
    private readonly IValidator<CreateTaxRuleRequestDto> _createTaxValidator;
    private readonly IValidator<UpdateTaxRuleRequestDto> _updateTaxValidator;
    private readonly IValidator<CreatePriceRuleRequestDto> _createPriceValidator;
    private readonly IValidator<UpdatePriceRuleRequestDto> _updatePriceValidator;

    public AdminPricingController(
        IPricingService pricingService,
        IValidator<CreateTaxRuleRequestDto> createTaxValidator,
        IValidator<UpdateTaxRuleRequestDto> updateTaxValidator,
        IValidator<CreatePriceRuleRequestDto> createPriceValidator,
        IValidator<UpdatePriceRuleRequestDto> updatePriceValidator)
    {
        _pricingService = pricingService;
        _createTaxValidator = createTaxValidator;
        _updateTaxValidator = updateTaxValidator;
        _createPriceValidator = createPriceValidator;
        _updatePriceValidator = updatePriceValidator;
    }

    [HttpGet("calculate/{variantId:guid}")]
    [HasPermission(Permissions.Pricing.View)]
    [ProducesResponseType(typeof(ApiResponse<CalculatedPriceDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> CalculatePrice(Guid variantId, CancellationToken cancellationToken)
    {
        var result = await _pricingService.CalculatePriceAsync(variantId, cancellationToken);
        return HandleResult(result);
    }

    #region Tax Rules
    [HttpGet("tax-rules")]
    [HasPermission(Permissions.Pricing.View)]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<TaxRuleDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult> GetTaxRules([FromQuery] bool includeInactive, CancellationToken cancellationToken)
    {
        var result = await _pricingService.GetTaxRulesAsync(includeInactive, cancellationToken);
        return HandleResult(result);
    }

    [HttpGet("tax-rules/{id:guid}")]
    [HasPermission(Permissions.Pricing.View)]
    [ProducesResponseType(typeof(ApiResponse<TaxRuleDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> GetTaxRuleById(Guid id, CancellationToken cancellationToken)
    {
        var result = await _pricingService.GetTaxRuleByIdAsync(id, cancellationToken);
        return HandleResult(result);
    }

    [HttpPost("tax-rules")]
    [HasPermission(Permissions.Pricing.Manage)]
    [ProducesResponseType(typeof(ApiResponse<TaxRuleDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult> CreateTaxRule([FromBody] CreateTaxRuleRequestDto request, CancellationToken cancellationToken)
    {
        var validation = await _createTaxValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            var firstError = validation.Errors[0];
            return HandleResult(Result.Failure(Error.Validation(firstError.PropertyName, firstError.ErrorMessage)));
        }

        var result = await _pricingService.CreateTaxRuleAsync(request, cancellationToken);
        return HandleResult(result);
    }

    [HttpPut("tax-rules/{id:guid}")]
    [HasPermission(Permissions.Pricing.Manage)]
    [ProducesResponseType(typeof(ApiResponse<TaxRuleDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> UpdateTaxRule(Guid id, [FromBody] UpdateTaxRuleRequestDto request, CancellationToken cancellationToken)
    {
        var validation = await _updateTaxValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            var firstError = validation.Errors[0];
            return HandleResult(Result.Failure(Error.Validation(firstError.PropertyName, firstError.ErrorMessage)));
        }

        var result = await _pricingService.UpdateTaxRuleAsync(id, request, cancellationToken);
        return HandleResult(result);
    }

    [HttpDelete("tax-rules/{id:guid}")]
    [HasPermission(Permissions.Pricing.Manage)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> DeleteTaxRule(Guid id, CancellationToken cancellationToken)
    {
        var result = await _pricingService.DeleteTaxRuleAsync(id, cancellationToken);
        return HandleResult(result);
    }
    #endregion

    #region Price Rules
    [HttpGet("rules")]
    [HasPermission(Permissions.Pricing.View)]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<PriceRuleDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult> GetPriceRules(CancellationToken cancellationToken)
    {
        var result = await _pricingService.GetPriceRulesAsync(cancellationToken);
        return HandleResult(result);
    }

    [HttpGet("rules/{id:guid}")]
    [HasPermission(Permissions.Pricing.View)]
    [ProducesResponseType(typeof(ApiResponse<PriceRuleDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> GetPriceRuleById(Guid id, CancellationToken cancellationToken)
    {
        var result = await _pricingService.GetPriceRuleByIdAsync(id, cancellationToken);
        return HandleResult(result);
    }

    [HttpPost("rules")]
    [HasPermission(Permissions.Pricing.Manage)]
    [ProducesResponseType(typeof(ApiResponse<PriceRuleDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult> CreatePriceRule([FromBody] CreatePriceRuleRequestDto request, CancellationToken cancellationToken)
    {
        var validation = await _createPriceValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            var firstError = validation.Errors[0];
            return HandleResult(Result.Failure(Error.Validation(firstError.PropertyName, firstError.ErrorMessage)));
        }

        var result = await _pricingService.CreatePriceRuleAsync(request, cancellationToken);
        return HandleResult(result);
    }

    [HttpPut("rules/{id:guid}")]
    [HasPermission(Permissions.Pricing.Manage)]
    [ProducesResponseType(typeof(ApiResponse<PriceRuleDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> UpdatePriceRule(Guid id, [FromBody] UpdatePriceRuleRequestDto request, CancellationToken cancellationToken)
    {
        var validation = await _updatePriceValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            var firstError = validation.Errors[0];
            return HandleResult(Result.Failure(Error.Validation(firstError.PropertyName, firstError.ErrorMessage)));
        }

        var result = await _pricingService.UpdatePriceRuleAsync(id, request, cancellationToken);
        return HandleResult(result);
    }

    [HttpDelete("rules/{id:guid}")]
    [HasPermission(Permissions.Pricing.Manage)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> DeletePriceRule(Guid id, CancellationToken cancellationToken)
    {
        var result = await _pricingService.DeletePriceRuleAsync(id, cancellationToken);
        return HandleResult(result);
    }
    #endregion
}

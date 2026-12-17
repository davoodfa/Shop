using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shop.Api.Common;
using Shop.Application.Common;
using Shop.Application.Modules.Catalog;
using Shop.Domain.Modules.Identity;
using Shop.Infrastructure.Authentication;

namespace Shop.Api.Controllers.Admin;

[Authorize]
[Route("api/v1/admin/attributes")]
public class AdminAttributesController : ApiController
{
    private readonly IAttributeService _attributeService;
    private readonly IValidator<CreateAttributeRequestDto> _createValidator;
    private readonly IValidator<UpdateAttributeRequestDto> _updateValidator;

    public AdminAttributesController(
        IAttributeService attributeService,
        IValidator<CreateAttributeRequestDto> createValidator,
        IValidator<UpdateAttributeRequestDto> updateValidator)
    {
        _attributeService = attributeService;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
    }

    [HttpGet]
    [HasPermission(Permissions.Catalog.View)]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<ProductAttributeDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult> GetAll(CancellationToken cancellationToken)
    {
        var result = await _attributeService.GetAllAttributesAsync(cancellationToken);
        return HandleResult(result);
    }

    [HttpGet("{id:guid}")]
    [HasPermission(Permissions.Catalog.View)]
    [ProducesResponseType(typeof(ApiResponse<ProductAttributeDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await _attributeService.GetAttributeByIdAsync(id, cancellationToken);
        return HandleResult(result);
    }

    [HttpPost]
    [HasPermission(Permissions.Catalog.Manage)]
    [ProducesResponseType(typeof(ApiResponse<ProductAttributeDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult> Create([FromBody] CreateAttributeRequestDto request, CancellationToken cancellationToken)
    {
        var validation = await _createValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            var firstError = validation.Errors[0];
            return HandleResult(Result.Failure(Error.Validation(firstError.PropertyName, firstError.ErrorMessage)));
        }

        var result = await _attributeService.CreateAttributeAsync(request, cancellationToken);
        return HandleResult(result);
    }

    [HttpPut("{id:guid}")]
    [HasPermission(Permissions.Catalog.Manage)]
    [ProducesResponseType(typeof(ApiResponse<ProductAttributeDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult> Update(Guid id, [FromBody] UpdateAttributeRequestDto request, CancellationToken cancellationToken)
    {
        var validation = await _updateValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            var firstError = validation.Errors[0];
            return HandleResult(Result.Failure(Error.Validation(firstError.PropertyName, firstError.ErrorMessage)));
        }

        var result = await _attributeService.UpdateAttributeAsync(id, request, cancellationToken);
        return HandleResult(result);
    }

    [HttpPost("{id:guid}/values")]
    [HasPermission(Permissions.Catalog.Manage)]
    [ProducesResponseType(typeof(ApiResponse<AttributeValueDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> AddValue(Guid id, [FromBody] AddAttributeValueRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Value))
        {
            return HandleResult(Result.Failure(Error.Validation("Value", "Attribute value cannot be empty.")));
        }

        var result = await _attributeService.AddAttributeValueAsync(id, request.Value, request.DisplayOrder, cancellationToken);
        return HandleResult(result);
    }

    [HttpDelete("{id:guid}/values/{valueId:guid}")]
    [HasPermission(Permissions.Catalog.Manage)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> DeleteValue(Guid id, Guid valueId, CancellationToken cancellationToken)
    {
        var result = await _attributeService.DeleteAttributeValueAsync(id, valueId, cancellationToken);
        return HandleResult(result);
    }

    [HttpDelete("{id:guid}")]
    [HasPermission(Permissions.Catalog.Manage)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var result = await _attributeService.DeleteAttributeAsync(id, cancellationToken);
        return HandleResult(result);
    }
}

public record AddAttributeValueRequest(string Value, int DisplayOrder = 0);

using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shop.Api.Common;
using Shop.Application.Common;
using Shop.Application.Modules.Identity;
using Shop.Domain.Modules.Identity;
using Shop.Infrastructure.Authentication;

namespace Shop.Api.Controllers.Admin;

[Authorize]
[Route("api/v1/admin/roles")]
public class RolesController : ApiController
{
    private readonly IRoleManagementService _roleManagementService;
    private readonly IValidator<CreateRoleDto> _createRoleValidator;

    public RolesController(
        IRoleManagementService roleManagementService,
        IValidator<CreateRoleDto> createRoleValidator)
    {
        _roleManagementService = roleManagementService;
        _createRoleValidator = createRoleValidator;
    }

    [HttpGet]
    [HasPermission(Permissions.RolesManagement.Manage)]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<RoleDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult> GetRoles(CancellationToken cancellationToken)
    {
        var result = await _roleManagementService.GetRolesAsync(cancellationToken);
        return HandleResult(result);
    }

    [HttpGet("{id:guid}")]
    [HasPermission(Permissions.RolesManagement.Manage)]
    [ProducesResponseType(typeof(ApiResponse<RoleDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> GetRoleById(Guid id, CancellationToken cancellationToken)
    {
        var result = await _roleManagementService.GetRoleByIdAsync(id, cancellationToken);
        return HandleResult(result);
    }

    [HttpPost]
    [HasPermission(Permissions.RolesManagement.Manage)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult> CreateRole([FromBody] CreateRoleDto request, CancellationToken cancellationToken)
    {
        var validation = await _createRoleValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            var errors = string.Join("; ", validation.Errors.Select(e => e.ErrorMessage));
            return HandleResult(Result.Failure<Guid>(Error.Validation("Validation.Error", errors)));
        }

        var result = await _roleManagementService.CreateRoleAsync(request, cancellationToken);
        return HandleResult(result);
    }

    [HttpPut("{id:guid}/permissions")]
    [HasPermission(Permissions.RolesManagement.Manage)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> UpdateRolePermissions(Guid id, [FromBody] UpdateRolePermissionsDto request, CancellationToken cancellationToken)
    {
        var result = await _roleManagementService.UpdateRolePermissionsAsync(id, request.Permissions, cancellationToken);
        return HandleResult(result);
    }

    [HttpGet("/api/v1/admin/permissions")]
    [HasPermission(Permissions.RolesManagement.Manage)]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<PermissionGroupDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult> GetPermissions(CancellationToken cancellationToken)
    {
        var result = await _roleManagementService.GetPermissionsAsync(cancellationToken);
        return HandleResult(result);
    }
}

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
[Route("api/v1/admin/users")]
public class UsersController : ApiController
{
    private readonly IUserManagementService _userManagementService;
    private readonly IValidator<CreateStaffUserDto> _createStaffValidator;

    public UsersController(
        IUserManagementService userManagementService,
        IValidator<CreateStaffUserDto> createStaffValidator)
    {
        _userManagementService = userManagementService;
        _createStaffValidator = createStaffValidator;
    }

    [HttpGet]
    [HasPermission(Permissions.Users.View)]
    [ProducesResponseType(typeof(ApiResponse<PagedList<UserSummaryDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult> GetUsers([FromQuery] UserFilterParams filter, CancellationToken cancellationToken)
    {
        var result = await _userManagementService.GetUsersPagedAsync(filter, cancellationToken);
        return HandleResult(result);
    }

    [HttpGet("{id:guid}")]
    [HasPermission(Permissions.Users.View)]
    [ProducesResponseType(typeof(ApiResponse<UserDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> GetUserById(Guid id, CancellationToken cancellationToken)
    {
        var result = await _userManagementService.GetUserByIdAsync(id, cancellationToken);
        return HandleResult(result);
    }

    [HttpPost]
    [HasPermission(Permissions.Users.Manage)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult> CreateStaffUser([FromBody] CreateStaffUserDto request, CancellationToken cancellationToken)
    {
        var validation = await _createStaffValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            var errors = string.Join("; ", validation.Errors.Select(e => e.ErrorMessage));
            return HandleResult(Result.Failure<Guid>(Error.Validation("Validation.Error", errors)));
        }

        var result = await _userManagementService.CreateStaffUserAsync(request, cancellationToken);
        return HandleResult(result);
    }

    [HttpPut("{id:guid}/roles")]
    [HasPermission(Permissions.Users.Manage)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> UpdateUserRoles(Guid id, [FromBody] UpdateUserRolesDto request, CancellationToken cancellationToken)
    {
        var result = await _userManagementService.UpdateUserRolesAsync(id, request.RoleIds, cancellationToken);
        return HandleResult(result);
    }

    [HttpPut("{id:guid}/status")]
    [HasPermission(Permissions.Users.Manage)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> SetUserStatus(Guid id, [FromBody] SetUserStatusDto request, CancellationToken cancellationToken)
    {
        var result = await _userManagementService.SetUserActiveStatusAsync(id, request.IsActive, cancellationToken);
        return HandleResult(result);
    }

    [HttpPost("{id:guid}/unlock")]
    [HasPermission(Permissions.Users.Manage)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> UnlockUser(Guid id, CancellationToken cancellationToken)
    {
        var result = await _userManagementService.UnlockUserAsync(id, cancellationToken);
        return HandleResult(result);
    }
}

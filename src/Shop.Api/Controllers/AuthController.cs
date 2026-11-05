using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shop.Api.Common;
using Shop.Application.Common;
using Shop.Application.Modules.Identity;

namespace Shop.Api.Controllers;

[Route("api/v1/auth")]
public class AuthController : ApiController
{
    private readonly IIdentityService _identityService;
    private readonly IValidator<RegisterRequestDto> _registerValidator;
    private readonly IValidator<LoginRequestDto> _loginValidator;
    private readonly ICurrentUserService _currentUserService;

    public AuthController(
        IIdentityService identityService,
        IValidator<RegisterRequestDto> registerValidator,
        IValidator<LoginRequestDto> loginValidator,
        ICurrentUserService currentUserService)
    {
        _identityService = identityService;
        _registerValidator = registerValidator;
        _loginValidator = loginValidator;
        _currentUserService = currentUserService;
    }

    [HttpPost("register")]
    [ProducesResponseType(typeof(ApiResponse<AuthResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult> Register([FromBody] RegisterRequestDto request, CancellationToken cancellationToken)
    {
        var validation = await _registerValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            var errors = string.Join("; ", validation.Errors.Select(e => e.ErrorMessage));
            return HandleResult(Result.Failure<AuthResponseDto>(Error.Validation("Validation.Error", errors)));
        }

        var result = await _identityService.RegisterCustomerAsync(request, cancellationToken);
        return HandleResult(result);
    }

    [HttpPost("login")]
    [ProducesResponseType(typeof(ApiResponse<AuthResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult> Login([FromBody] LoginRequestDto request, CancellationToken cancellationToken)
    {
        var validation = await _loginValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            var errors = string.Join("; ", validation.Errors.Select(e => e.ErrorMessage));
            return HandleResult(Result.Failure<AuthResponseDto>(Error.Validation("Validation.Error", errors)));
        }

        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        var result = await _identityService.LoginAsync(request, ip, cancellationToken);
        return HandleResult(result);
    }

    [HttpPost("refresh-token")]
    [ProducesResponseType(typeof(ApiResponse<AuthResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult> RefreshToken([FromBody] RefreshTokenRequestDto request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            return HandleResult(Result.Failure<AuthResponseDto>(Error.Validation("Validation.Required", "RefreshToken is required.")));
        }

        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        var result = await _identityService.RefreshTokenAsync(request.RefreshToken, ip, cancellationToken);
        return HandleResult(result);
    }

    [HttpPost("revoke-token")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> RevokeToken([FromBody] RevokeTokenRequestDto request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            return HandleResult(Result.Failure(Error.Validation("Validation.Required", "RefreshToken is required.")));
        }

        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        var result = await _identityService.RevokeTokenAsync(request.RefreshToken, ip, cancellationToken);
        return HandleResult(result);
    }

    [Authorize]
    [HttpGet("me")]
    [ProducesResponseType(typeof(ApiResponse<CurrentUserDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> GetCurrentUser(CancellationToken cancellationToken)
    {
        if (!_currentUserService.UserId.HasValue)
        {
            return HandleResult(Result.Failure<CurrentUserDto>(Error.Unauthorized("Auth.Unauthorized", "User is not authenticated.")));
        }

        var result = await _identityService.GetCurrentUserAsync(_currentUserService.UserId.Value, cancellationToken);
        return HandleResult(result);
    }
}

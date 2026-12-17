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
    private readonly IValidator<SendOtpRequestDto> _sendOtpValidator;
    private readonly IValidator<VerifyOtpRequestDto> _verifyOtpValidator;
    private readonly IValidator<RegisterRequestDto> _registerValidator;
    private readonly IValidator<LoginRequestDto> _loginValidator;
    private readonly IValidator<ForgotPasswordRequestDto> _forgotPasswordValidator;
    private readonly IValidator<ResetPasswordRequestDto> _resetPasswordValidator;
    private readonly IValidator<ChangePasswordRequestDto> _changePasswordValidator;
    private readonly IValidator<UpdateProfileRequestDto> _updateProfileValidator;
    private readonly ICurrentUserService _currentUserService;

    public AuthController(
        IIdentityService identityService,
        IValidator<SendOtpRequestDto> sendOtpValidator,
        IValidator<VerifyOtpRequestDto> verifyOtpValidator,
        IValidator<RegisterRequestDto> registerValidator,
        IValidator<LoginRequestDto> loginValidator,
        IValidator<ForgotPasswordRequestDto> forgotPasswordValidator,
        IValidator<ResetPasswordRequestDto> resetPasswordValidator,
        IValidator<ChangePasswordRequestDto> changePasswordValidator,
        IValidator<UpdateProfileRequestDto> updateProfileValidator,
        ICurrentUserService currentUserService)
    {
        _identityService = identityService;
        _sendOtpValidator = sendOtpValidator;
        _verifyOtpValidator = verifyOtpValidator;
        _registerValidator = registerValidator;
        _loginValidator = loginValidator;
        _forgotPasswordValidator = forgotPasswordValidator;
        _resetPasswordValidator = resetPasswordValidator;
        _changePasswordValidator = changePasswordValidator;
        _updateProfileValidator = updateProfileValidator;
        _currentUserService = currentUserService;
    }

    [HttpPost("send-otp")]
    [ProducesResponseType(typeof(ApiResponse<SendOtpResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult> SendOtp([FromBody] SendOtpRequestDto request, CancellationToken cancellationToken)
    {
        var validation = await _sendOtpValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            var errors = string.Join("; ", validation.Errors.Select(e => e.ErrorMessage));
            return HandleResult(Result.Failure<SendOtpResponseDto>(Error.Validation("Validation.Error", errors)));
        }

        var result = await _identityService.SendOtpAsync(request, cancellationToken);
        return HandleResult(result);
    }

    [HttpPost("verify-otp")]
    [ProducesResponseType(typeof(ApiResponse<AuthResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult> VerifyOtp([FromBody] VerifyOtpRequestDto request, CancellationToken cancellationToken)
    {
        var validation = await _verifyOtpValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            var errors = string.Join("; ", validation.Errors.Select(e => e.ErrorMessage));
            return HandleResult(Result.Failure<AuthResponseDto>(Error.Validation("Validation.Error", errors)));
        }

        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        var result = await _identityService.VerifyOtpAsync(request, ip, cancellationToken);
        return HandleResult(result);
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
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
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

    [Authorize]
    [HttpPost("logout")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    public async Task<ActionResult> Logout([FromBody] RevokeTokenRequestDto request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            return HandleResult(Result.Failure(Error.Validation("Validation.Required", "RefreshToken is required.")));
        }

        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        var result = await _identityService.LogoutAsync(request.RefreshToken, ip, cancellationToken);
        return HandleResult(result);
    }

    [HttpPost("forgot-password")]
    [ProducesResponseType(typeof(ApiResponse<string>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult> ForgotPassword([FromBody] ForgotPasswordRequestDto request, CancellationToken cancellationToken)
    {
        var validation = await _forgotPasswordValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            var errors = string.Join("; ", validation.Errors.Select(e => e.ErrorMessage));
            return HandleResult(Result.Failure<string>(Error.Validation("Validation.Error", errors)));
        }

        var result = await _identityService.ForgotPasswordAsync(request, cancellationToken);
        return HandleResult(result);
    }

    [HttpPost("reset-password")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult> ResetPassword([FromBody] ResetPasswordRequestDto request, CancellationToken cancellationToken)
    {
        var validation = await _resetPasswordValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            var errors = string.Join("; ", validation.Errors.Select(e => e.ErrorMessage));
            return HandleResult(Result.Failure(Error.Validation("Validation.Error", errors)));
        }

        var result = await _identityService.ResetPasswordAsync(request, cancellationToken);
        return HandleResult(result);
    }

    [HttpPost("verify-email")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult> VerifyEmail([FromBody] VerifyEmailRequestDto request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Token))
        {
            return HandleResult(Result.Failure(Error.Validation("Validation.Required", "Email and Token are required.")));
        }

        var result = await _identityService.VerifyEmailAsync(request, cancellationToken);
        return HandleResult(result);
    }

    [HttpPost("resend-verification-email")]
    [ProducesResponseType(typeof(ApiResponse<string>), StatusCodes.Status200OK)]
    public async Task<ActionResult> ResendVerificationEmail([FromBody] ResendVerificationEmailRequestDto request, CancellationToken cancellationToken)
    {
        var result = await _identityService.ResendVerificationEmailAsync(request.Email, cancellationToken);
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

    [Authorize]
    [HttpPut("me")]
    [ProducesResponseType(typeof(ApiResponse<CurrentUserDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> UpdateCurrentUser([FromBody] UpdateProfileRequestDto request, CancellationToken cancellationToken)
    {
        var validation = await _updateProfileValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            var errors = string.Join("; ", validation.Errors.Select(e => e.ErrorMessage));
            return HandleResult(Result.Failure<CurrentUserDto>(Error.Validation("Validation.Error", errors)));
        }

        if (!_currentUserService.UserId.HasValue)
        {
            return HandleResult(Result.Failure<CurrentUserDto>(Error.Unauthorized("Auth.Unauthorized", "User is not authenticated.")));
        }

        var result = await _identityService.UpdateProfileAsync(_currentUserService.UserId.Value, request, cancellationToken);
        return HandleResult(result);
    }

    [Authorize]
    [HttpPost("change-password")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult> ChangePassword([FromBody] ChangePasswordRequestDto request, CancellationToken cancellationToken)
    {
        var validation = await _changePasswordValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            var errors = string.Join("; ", validation.Errors.Select(e => e.ErrorMessage));
            return HandleResult(Result.Failure(Error.Validation("Validation.Error", errors)));
        }

        if (!_currentUserService.UserId.HasValue)
        {
            return HandleResult(Result.Failure(Error.Unauthorized("Auth.Unauthorized", "User is not authenticated.")));
        }

        var result = await _identityService.ChangePasswordAsync(_currentUserService.UserId.Value, request, cancellationToken);
        return HandleResult(result);
    }

    [Authorize]
    [HttpGet("sessions")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<UserSessionDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult> GetSessions(CancellationToken cancellationToken)
    {
        if (!_currentUserService.UserId.HasValue)
        {
            return HandleResult(Result.Failure<IReadOnlyList<UserSessionDto>>(Error.Unauthorized("Auth.Unauthorized", "User is not authenticated.")));
        }

        var result = await _identityService.GetUserSessionsAsync(_currentUserService.UserId.Value, cancellationToken);
        return HandleResult(result);
    }

    [Authorize]
    [HttpPost("sessions/{sessionId:guid}/revoke")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> RevokeSession(Guid sessionId, CancellationToken cancellationToken)
    {
        if (!_currentUserService.UserId.HasValue)
        {
            return HandleResult(Result.Failure(Error.Unauthorized("Auth.Unauthorized", "User is not authenticated.")));
        }

        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        var result = await _identityService.RevokeSessionAsync(_currentUserService.UserId.Value, sessionId, ip, cancellationToken);
        return HandleResult(result);
    }

    [Authorize]
    [HttpPost("sessions/revoke-all")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    public async Task<ActionResult> RevokeAllSessions(CancellationToken cancellationToken)
    {
        if (!_currentUserService.UserId.HasValue)
        {
            return HandleResult(Result.Failure(Error.Unauthorized("Auth.Unauthorized", "User is not authenticated.")));
        }

        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        var result = await _identityService.RevokeAllSessionsAsync(_currentUserService.UserId.Value, ip, cancellationToken);
        return HandleResult(result);
    }
}

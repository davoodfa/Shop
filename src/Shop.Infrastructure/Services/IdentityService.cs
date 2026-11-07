using Microsoft.EntityFrameworkCore;
using Shop.Application.Common;
using Shop.Application.Modules.Identity;
using Shop.Domain.Modules.Identity;
using Shop.Infrastructure.Persistence;

namespace Shop.Infrastructure.Services;

public class IdentityService : IIdentityService
{
    private readonly ShopDbContext _context;
    private readonly IPasswordHasherService _passwordHasher;
    private readonly ITokenService _tokenService;
    private readonly IDateTimeProvider _dateTimeProvider;

    public IdentityService(
        ShopDbContext context,
        IPasswordHasherService passwordHasher,
        ITokenService tokenService,
        IDateTimeProvider dateTimeProvider)
    {
        _context = context;
        _passwordHasher = passwordHasher;
        _tokenService = tokenService;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<Result<AuthResponseDto>> RegisterCustomerAsync(RegisterRequestDto request, CancellationToken cancellationToken = default)
    {
        var normalizedEmail = request.Email.Trim().ToUpperInvariant();
        var emailExists = await _context.Users
            .AnyAsync(u => u.NormalizedEmail == normalizedEmail, cancellationToken);

        if (emailExists)
        {
            return Error.Conflict("User.EmailAlreadyExists", "A user with this email address already exists.");
        }

        var passwordHash = _passwordHasher.HashPassword(request.Password);
        var user = User.Create(request.Email, passwordHash, request.FirstName, request.LastName, request.PhoneNumber);

        // Ensure default Customer role exists
        var customerRole = await _context.Roles
            .FirstOrDefaultAsync(r => r.NormalizedName == Roles.Customer.ToUpperInvariant(), cancellationToken);

        if (customerRole is null)
        {
            customerRole = new Role(Guid.NewGuid(), Roles.Customer, "Default customer role");
            _context.Roles.Add(customerRole);
        }

        user.AddRole(customerRole.Id);
        user.GenerateEmailConfirmationToken(_dateTimeProvider.UtcNow);

        var refreshTokenString = _tokenService.GenerateRefreshToken();
        var expiry = _tokenService.GetRefreshTokenExpiry();
        var refreshToken = user.AddRefreshToken(refreshTokenString, expiry);

        _context.Users.Add(user);
        _context.RefreshTokens.Add(refreshToken);
        await _context.SaveChangesAsync(cancellationToken);

        var roles = new[] { Roles.Customer };
        var permissions = Array.Empty<string>();
        var accessToken = _tokenService.GenerateAccessToken(user.Id, user.Email, roles, permissions);

        var userDto = new CurrentUserDto(
            user.Id,
            user.Email,
            user.FirstName,
            user.LastName,
            user.PhoneNumber,
            user.EmailConfirmed,
            roles,
            permissions);

        return new AuthResponseDto(accessToken, refreshTokenString, expiry, userDto);
    }

    public async Task<Result<AuthResponseDto>> LoginAsync(LoginRequestDto request, string? ipAddress = null, CancellationToken cancellationToken = default)
    {
        var normalizedEmail = request.Email.Trim().ToUpperInvariant();
        var user = await _context.Users
            .Include(u => u.UserRoles)
            .ThenInclude(ur => ur.Role)
            .ThenInclude(r => r.Permissions)
            .Include(u => u.RefreshTokens)
            .FirstOrDefaultAsync(u => u.NormalizedEmail == normalizedEmail, cancellationToken);

        if (user is null)
        {
            return Error.Unauthorized("Auth.InvalidCredentials", "Invalid email or password.");
        }

        var now = _dateTimeProvider.UtcNow;

        if (user.IsLockedOut(now))
        {
            var remaining = Math.Ceiling((user.LockoutEndUtc!.Value - now).TotalMinutes);
            return Error.Forbidden("Auth.AccountLockedOut", $"Account is locked due to multiple failed login attempts. Please try again in {remaining} minutes.");
        }

        if (!user.IsActive)
        {
            return Error.Unauthorized("Auth.AccountInactive", "Your account is deactivated. Please contact support.");
        }

        if (!_passwordHasher.VerifyPassword(request.Password, user.PasswordHash))
        {
            user.RecordFailedLogin(now);
            await _context.SaveChangesAsync(cancellationToken);

            if (user.IsLockedOut(now))
            {
                return Error.Forbidden("Auth.AccountLockedOut", "Too many failed login attempts. Account has been locked for 15 minutes.");
            }

            return Error.Unauthorized("Auth.InvalidCredentials", "Invalid email or password.");
        }

        // Reset failed login counter on success
        user.ResetAccessFailedCount();

        var refreshTokenString = _tokenService.GenerateRefreshToken();
        var expiry = _tokenService.GetRefreshTokenExpiry();
        var newRefreshToken = user.AddRefreshToken(refreshTokenString, expiry, ipAddress);
        _context.RefreshTokens.Add(newRefreshToken);

        await _context.SaveChangesAsync(cancellationToken);

        var roles = user.UserRoles.Select(ur => ur.Role.Name).Distinct().ToList();
        var permissions = user.UserRoles
            .SelectMany(ur => ur.Role.Permissions)
            .Select(p => p.PermissionCode)
            .Distinct()
            .ToList();

        var accessToken = _tokenService.GenerateAccessToken(user.Id, user.Email, roles, permissions);

        var userDto = new CurrentUserDto(
            user.Id,
            user.Email,
            user.FirstName,
            user.LastName,
            user.PhoneNumber,
            user.EmailConfirmed,
            roles,
            permissions);

        return new AuthResponseDto(accessToken, refreshTokenString, expiry, userDto);
    }

    public async Task<Result> LogoutAsync(string refreshToken, string? ipAddress = null, CancellationToken cancellationToken = default)
    {
        var user = await _context.Users
            .Include(u => u.RefreshTokens)
            .FirstOrDefaultAsync(u => u.RefreshTokens.Any(t => t.Token == refreshToken), cancellationToken);

        if (user is null)
        {
            return Result.Success(); // Idempotent logout
        }

        user.RevokeRefreshToken(refreshToken, ipAddress);
        await _context.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }

    public async Task<Result<AuthResponseDto>> RefreshTokenAsync(string refreshToken, string? ipAddress = null, CancellationToken cancellationToken = default)
    {
        var user = await _context.Users
            .Include(u => u.UserRoles)
            .ThenInclude(ur => ur.Role)
            .ThenInclude(r => r.Permissions)
            .Include(u => u.RefreshTokens)
            .FirstOrDefaultAsync(u => u.RefreshTokens.Any(t => t.Token == refreshToken), cancellationToken);

        if (user is null)
        {
            return Error.Unauthorized("Auth.InvalidRefreshToken", "Invalid refresh token.");
        }

        var tokenRecord = user.RefreshTokens.First(t => t.Token == refreshToken);

        if (tokenRecord.IsRevoked)
        {
            // Possible token reuse attack - invalidate all user sessions
            user.RevokeAllRefreshTokens(ipAddress);
            await _context.SaveChangesAsync(cancellationToken);
            return Error.Unauthorized("Auth.RevokedTokenReuse", "Revoked refresh token reused. All sessions revoked for security.");
        }

        if (tokenRecord.IsExpired)
        {
            return Error.Unauthorized("Auth.ExpiredRefreshToken", "Refresh token has expired.");
        }

        if (!user.IsActive)
        {
            return Error.Unauthorized("Auth.AccountInactive", "Your account is deactivated.");
        }

        // Rotate token
        var newRefreshTokenString = _tokenService.GenerateRefreshToken();
        var newExpiry = _tokenService.GetRefreshTokenExpiry();
        tokenRecord.Revoke(ipAddress, newRefreshTokenString);
        var rotatedRefreshToken = user.AddRefreshToken(newRefreshTokenString, newExpiry, ipAddress);
        _context.RefreshTokens.Add(rotatedRefreshToken);

        await _context.SaveChangesAsync(cancellationToken);

        var roles = user.UserRoles.Select(ur => ur.Role.Name).Distinct().ToList();
        var permissions = user.UserRoles
            .SelectMany(ur => ur.Role.Permissions)
            .Select(p => p.PermissionCode)
            .Distinct()
            .ToList();

        var accessToken = _tokenService.GenerateAccessToken(user.Id, user.Email, roles, permissions);

        var userDto = new CurrentUserDto(
            user.Id,
            user.Email,
            user.FirstName,
            user.LastName,
            user.PhoneNumber,
            user.EmailConfirmed,
            roles,
            permissions);

        return new AuthResponseDto(accessToken, newRefreshTokenString, newExpiry, userDto);
    }

    public async Task<Result<string>> ForgotPasswordAsync(ForgotPasswordRequestDto request, CancellationToken cancellationToken = default)
    {
        var normalizedEmail = request.Email.Trim().ToUpperInvariant();
        var user = await _context.Users.FirstOrDefaultAsync(u => u.NormalizedEmail == normalizedEmail, cancellationToken);

        // Security: Always return success to prevent email enumeration attacks
        if (user is null || !user.IsActive)
        {
            return Result.Success("If your email is registered, you will receive password reset instructions.");
        }

        var token = user.GeneratePasswordResetToken(_dateTimeProvider.UtcNow);
        await _context.SaveChangesAsync(cancellationToken);

        return Result.Success(token);
    }

    public async Task<Result> ResetPasswordAsync(ResetPasswordRequestDto request, CancellationToken cancellationToken = default)
    {
        var normalizedEmail = request.Email.Trim().ToUpperInvariant();
        var user = await _context.Users.FirstOrDefaultAsync(u => u.NormalizedEmail == normalizedEmail, cancellationToken);

        if (user is null)
        {
            return Error.Validation("Auth.InvalidResetToken", "Invalid email or reset token.");
        }

        var newPasswordHash = _passwordHasher.HashPassword(request.NewPassword);
        var success = user.ResetPasswordWithToken(request.Token, newPasswordHash, _dateTimeProvider.UtcNow);

        if (!success)
        {
            return Error.Validation("Auth.InvalidResetToken", "Invalid or expired reset token.");
        }

        await _context.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result> VerifyEmailAsync(VerifyEmailRequestDto request, CancellationToken cancellationToken = default)
    {
        var normalizedEmail = request.Email.Trim().ToUpperInvariant();
        var user = await _context.Users.FirstOrDefaultAsync(u => u.NormalizedEmail == normalizedEmail, cancellationToken);

        if (user is null)
        {
            return Error.Validation("Auth.InvalidVerificationToken", "Invalid email or verification token.");
        }

        var success = user.ConfirmEmail(request.Token, _dateTimeProvider.UtcNow);
        if (!success)
        {
            return Error.Validation("Auth.InvalidVerificationToken", "Invalid or expired verification token.");
        }

        await _context.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result<string>> ResendVerificationEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        var normalizedEmail = email.Trim().ToUpperInvariant();
        var user = await _context.Users.FirstOrDefaultAsync(u => u.NormalizedEmail == normalizedEmail, cancellationToken);

        if (user is null || user.EmailConfirmed)
        {
            return Result.Success("Verification email sent if applicable.");
        }

        var token = user.GenerateEmailConfirmationToken(_dateTimeProvider.UtcNow);
        await _context.SaveChangesAsync(cancellationToken);
        return Result.Success(token);
    }

    public async Task<Result<CurrentUserDto>> GetCurrentUserAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await _context.Users
            .Include(u => u.UserRoles)
            .ThenInclude(ur => ur.Role)
            .ThenInclude(r => r.Permissions)
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);

        if (user is null)
        {
            return Error.NotFound("User.NotFound", "User not found.");
        }

        var roles = user.UserRoles.Select(ur => ur.Role.Name).Distinct().ToList();
        var permissions = user.UserRoles
            .SelectMany(ur => ur.Role.Permissions)
            .Select(p => p.PermissionCode)
            .Distinct()
            .ToList();

        return new CurrentUserDto(
            user.Id,
            user.Email,
            user.FirstName,
            user.LastName,
            user.PhoneNumber,
            user.EmailConfirmed,
            roles,
            permissions);
    }

    public async Task<Result<CurrentUserDto>> UpdateProfileAsync(Guid userId, UpdateProfileRequestDto request, CancellationToken cancellationToken = default)
    {
        var user = await _context.Users
            .Include(u => u.UserRoles)
            .ThenInclude(ur => ur.Role)
            .ThenInclude(r => r.Permissions)
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);

        if (user is null)
        {
            return Error.NotFound("User.NotFound", "User not found.");
        }

        user.UpdateProfile(request.FirstName, request.LastName, request.PhoneNumber);
        await _context.SaveChangesAsync(cancellationToken);

        var roles = user.UserRoles.Select(ur => ur.Role.Name).Distinct().ToList();
        var permissions = user.UserRoles
            .SelectMany(ur => ur.Role.Permissions)
            .Select(p => p.PermissionCode)
            .Distinct()
            .ToList();

        return new CurrentUserDto(
            user.Id,
            user.Email,
            user.FirstName,
            user.LastName,
            user.PhoneNumber,
            user.EmailConfirmed,
            roles,
            permissions);
    }

    public async Task<Result> ChangePasswordAsync(Guid userId, ChangePasswordRequestDto request, CancellationToken cancellationToken = default)
    {
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
        if (user is null)
        {
            return Error.NotFound("User.NotFound", "User not found.");
        }

        if (!_passwordHasher.VerifyPassword(request.CurrentPassword, user.PasswordHash))
        {
            return Error.Validation("Auth.IncorrectPassword", "Current password is incorrect.");
        }

        var newHash = _passwordHasher.HashPassword(request.NewPassword);
        user.ChangePassword(newHash);

        await _context.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result<IReadOnlyList<UserSessionDto>>> GetUserSessionsAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var tokens = await _context.RefreshTokens
            .Where(t => t.UserId == userId)
            .OrderByDescending(t => t.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        var sessions = tokens.Select(t => new UserSessionDto(
            t.Id,
            t.CreatedByIp,
            t.CreatedAtUtc,
            t.ExpiresAtUtc,
            t.IsActive)).ToList();

        return sessions;
    }

    public async Task<Result> RevokeSessionAsync(Guid userId, Guid sessionId, string? ipAddress = null, CancellationToken cancellationToken = default)
    {
        var token = await _context.RefreshTokens
            .FirstOrDefaultAsync(t => t.Id == sessionId && t.UserId == userId, cancellationToken);

        if (token is null)
        {
            return Error.NotFound("Session.NotFound", "Session not found.");
        }

        token.Revoke(ipAddress);
        await _context.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result> RevokeAllSessionsAsync(Guid userId, string? ipAddress = null, CancellationToken cancellationToken = default)
    {
        var user = await _context.Users
            .Include(u => u.RefreshTokens)
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);

        if (user is null)
        {
            return Error.NotFound("User.NotFound", "User not found.");
        }

        user.RevokeAllRefreshTokens(ipAddress);
        await _context.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}

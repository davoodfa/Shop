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

    public IdentityService(
        ShopDbContext context,
        IPasswordHasherService passwordHasher,
        ITokenService tokenService)
    {
        _context = context;
        _passwordHasher = passwordHasher;
        _tokenService = tokenService;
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

        var refreshTokenString = _tokenService.GenerateRefreshToken();
        var expiry = _tokenService.GetRefreshTokenExpiry();
        user.AddRefreshToken(refreshTokenString, expiry);

        _context.Users.Add(user);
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

        if (user is null || !_passwordHasher.VerifyPassword(request.Password, user.PasswordHash))
        {
            return Error.Unauthorized("Auth.InvalidCredentials", "Invalid email or password.");
        }

        if (!user.IsActive)
        {
            return Error.Unauthorized("Auth.AccountInactive", "Your account is deactivated. Please contact support.");
        }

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
            roles,
            permissions);

        return new AuthResponseDto(accessToken, refreshTokenString, expiry, userDto);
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
            // Possible token reuse attack - revoke all user refresh tokens
            user.RevokeAllRefreshTokens(ipAddress);
            await _context.SaveChangesAsync(cancellationToken);
            return Error.Unauthorized("Auth.RevokedTokenReuse", "Revoked refresh token reused. All sessions revoked.");
        }

        if (tokenRecord.IsExpired)
        {
            return Error.Unauthorized("Auth.ExpiredRefreshToken", "Refresh token has expired.");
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
            roles,
            permissions);

        return new AuthResponseDto(accessToken, newRefreshTokenString, newExpiry, userDto);
    }

    public async Task<Result> RevokeTokenAsync(string refreshToken, string? ipAddress = null, CancellationToken cancellationToken = default)
    {
        var user = await _context.Users
            .Include(u => u.RefreshTokens)
            .FirstOrDefaultAsync(u => u.RefreshTokens.Any(t => t.Token == refreshToken), cancellationToken);

        if (user is null)
        {
            return Error.NotFound("Auth.TokenNotFound", "Token not found.");
        }

        user.RevokeRefreshToken(refreshToken, ipAddress);
        await _context.SaveChangesAsync(cancellationToken);

        return Result.Success();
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
            roles,
            permissions);
    }
}

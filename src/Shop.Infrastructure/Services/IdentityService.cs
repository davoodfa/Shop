using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Shop.Application.Common;
using Shop.Application.Modules.Identity;
using Shop.Application.Modules.Notifications;
using Shop.Domain.Modules.Identity;
using Shop.Infrastructure.Persistence;

namespace Shop.Infrastructure.Services;

public class IdentityService : IIdentityService
{
    private readonly ShopDbContext _context;
    private readonly IPasswordHasherService _passwordHasher;
    private readonly ITokenService _tokenService;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly ISmsProvider _smsProvider;
    private readonly INotificationService _notificationService;

    public IdentityService(
        ShopDbContext context,
        IPasswordHasherService passwordHasher,
        ITokenService tokenService,
        IDateTimeProvider dateTimeProvider,
        ISmsProvider smsProvider,
        INotificationService notificationService)
    {
        _context = context;
        _passwordHasher = passwordHasher;
        _tokenService = tokenService;
        _dateTimeProvider = dateTimeProvider;
        _smsProvider = smsProvider;
        _notificationService = notificationService;
    }

    private static string NormalizePhoneNumber(string phone)
    {
        var cleaned = phone.Trim().Replace(" ", "").Replace("-", "");
        if (cleaned.StartsWith("+98"))
        {
            cleaned = "0" + cleaned[3..];
        }
        else if (cleaned.StartsWith("0098"))
        {
            cleaned = "0" + cleaned[4..];
        }
        else if (!cleaned.StartsWith("0") && cleaned.StartsWith("9") && cleaned.Length == 10)
        {
            cleaned = "0" + cleaned;
        }
        return cleaned;
    }

    public async Task<Result<SendOtpResponseDto>> SendOtpAsync(SendOtpRequestDto request, CancellationToken cancellationToken = default)
    {
        var phone = NormalizePhoneNumber(request.PhoneNumber);
        if (!System.Text.RegularExpressions.Regex.IsMatch(phone, @"^09\d{9}$"))
        {
            return Error.Validation("PhoneNumber.Invalid", "شماره موبایل وارد شده نامعتبر است. فرمت صحیح: 09123456789");
        }

        var now = _dateTimeProvider.UtcNow;

        // Rate limiting check: check if an active OTP was requested within cooldown period
        var recentOtp = await _context.OtpVerifications
            .Where(o => o.PhoneNumber == phone && !o.IsUsed && o.ExpiresAtUtc > now)
            .OrderByDescending(o => o.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

        if (recentOtp is not null && (now - recentOtp.CreatedAtUtc).TotalSeconds < 120)
        {
            var remainingSeconds = 120 - (int)(now - recentOtp.CreatedAtUtc).TotalSeconds;
            return Error.Validation("Otp.TooManyRequests", $"کد تأیید به تازگی ارسال شده است. لطفاً {remainingSeconds} ثانیه دیگر مجدداً تلاش نمایید.");
        }

        // Generate 5-digit random OTP
        var otpCode = RandomNumberGenerator.GetInt32(10000, 100000).ToString();
        var expiresAt = now.AddMinutes(3);

        var otpVerification = new OtpVerification(Guid.NewGuid(), phone, otpCode, expiresAt);
        _context.OtpVerifications.Add(otpVerification);
        await _context.SaveChangesAsync(cancellationToken);

        // Send OTP via NotificationService (dispatches via active SMS provider and uses Verify template)
        var tokens = new Dictionary<string, string>
        {
            ["Code"] = otpCode
        };

        await _notificationService.SendNotificationAsync(
            notificationType: "CustomerOtp",
            recipient: phone,
            channel: Domain.Modules.Notifications.NotificationChannel.Sms,
            tokens: tokens,
            language: "fa",
            cancellationToken: cancellationToken);

        return new SendOtpResponseDto(phone, 180, "کد تأیید با موفقیت ارسال شد.");
    }

    public async Task<Result<AuthResponseDto>> VerifyOtpAsync(VerifyOtpRequestDto request, string? ipAddress = null, CancellationToken cancellationToken = default)
    {
        var phone = NormalizePhoneNumber(request.PhoneNumber);
        var inputCode = request.Code.Trim();
        var now = _dateTimeProvider.UtcNow;

        var otp = await _context.OtpVerifications
            .Where(o => o.PhoneNumber == phone && !o.IsUsed)
            .OrderByDescending(o => o.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

        if (otp is null || otp.IsExpired(now))
        {
            return Error.Validation("Otp.Expired", "کد تأیید منقضی شده یا نامعتبر است. لطفاً مجدداً درخواست ارسال کد دهید.");
        }

        if (otp.AttemptCount >= 5)
        {
            return Error.Validation("Otp.MaxAttemptsExceeded", "تعداد دفعات تلاش برای این کد بیش از حد مجاز بوده است. لطفاً کد جدید دریافت کنید.");
        }

        if (otp.Code != inputCode)
        {
            otp.IncrementAttempt();
            await _context.SaveChangesAsync(cancellationToken);
            return Error.Validation("Otp.InvalidCode", "کد وارد شده صحیح نمی‌باشد.");
        }

        otp.MarkAsUsed();

        // Check if customer exists by phone
        var user = await _context.Users
            .Include(u => u.UserRoles)
            .ThenInclude(ur => ur.Role)
            .ThenInclude(r => r.Permissions)
            .Include(u => u.RefreshTokens)
            .FirstOrDefaultAsync(u => u.PhoneNumber == phone, cancellationToken);

        if (user is null)
        {
            // Auto-register customer
            var randomPass = Convert.ToHexString(RandomNumberGenerator.GetBytes(16)) + "A1#";
            var tempPassHash = _passwordHasher.HashPassword(randomPass);
            user = User.CreateCustomerFromPhone(phone, tempPassHash);

            var customerRole = await _context.Roles
                .FirstOrDefaultAsync(r => r.NormalizedName == Roles.Customer.ToUpperInvariant(), cancellationToken);

            if (customerRole is null)
            {
                customerRole = new Role(Guid.NewGuid(), Roles.Customer, "Default customer role");
                _context.Roles.Add(customerRole);
            }

            user.AddRole(customerRole.Id);
            _context.Users.Add(user);
        }

        if (!user.IsActive)
        {
            return Error.Forbidden("Auth.AccountDeactivated", "حساب کاربری شما غیرفعال شده است. لطفاً با پشتیبانی تماس بگیرید.");
        }

        if (user.IsLockedOut(now))
        {
            var remaining = Math.Ceiling((user.LockoutEndUtc!.Value - now).TotalMinutes);
            return Error.Forbidden("Auth.AccountLockedOut", $"حساب کاربری به دلیل تلاش‌های ناموفق متعدد مسدود شده است. لطفاً {remaining} دقیقه دیگر مجدداً تلاش نمایید.");
        }

        user.ResetAccessFailedCount();

        var refreshTokenString = _tokenService.GenerateRefreshToken();
        var expiry = _tokenService.GetRefreshTokenExpiry();
        var refreshToken = user.AddRefreshToken(refreshTokenString, expiry, ipAddress);
        _context.RefreshTokens.Add(refreshToken);

        await _context.SaveChangesAsync(cancellationToken);

        var roles = user.UserRoles.Select(ur => ur.Role.Name).ToList();
        if (roles.Count == 0)
        {
            roles.Add(Roles.Customer);
        }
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

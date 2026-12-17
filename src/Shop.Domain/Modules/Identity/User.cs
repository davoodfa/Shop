using System.Security.Cryptography;
using Shop.Domain.Common;

namespace Shop.Domain.Modules.Identity;

public class User : AggregateRoot<Guid>, IAuditableEntity, ISoftDeletable
{
    public string Email { get; private set; } = string.Empty;
    public string NormalizedEmail { get; private set; } = string.Empty;
    public string PasswordHash { get; private set; } = string.Empty;
    public string FirstName { get; private set; } = string.Empty;
    public string LastName { get; private set; } = string.Empty;
    public string? PhoneNumber { get; private set; }
    public bool IsActive { get; private set; } = true;
    public bool EmailConfirmed { get; private set; } = false;
    public string SecurityStamp { get; private set; } = Guid.NewGuid().ToString("N");

    // Account Lockout
    public int AccessFailedCount { get; private set; } = 0;
    public DateTime? LockoutEndUtc { get; private set; }

    // Email Verification
    public string? EmailConfirmationToken { get; private set; }
    public DateTime? EmailConfirmationTokenExpiresAtUtc { get; private set; }

    // Password Reset
    public string? PasswordResetToken { get; private set; }
    public DateTime? PasswordResetTokenExpiresAtUtc { get; private set; }

    // Auditing
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public string? CreatedBy { get; set; }
    public DateTime? LastModifiedAtUtc { get; set; }
    public string? LastModifiedBy { get; set; }

    // Soft delete
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAtUtc { get; set; }
    public string? DeletedBy { get; set; }

    private readonly List<UserRole> _userRoles = new();
    public IReadOnlyCollection<UserRole> UserRoles => _userRoles;

    private readonly List<RefreshToken> _refreshTokens = new();
    public IReadOnlyCollection<RefreshToken> RefreshTokens => _refreshTokens;

    private readonly List<CustomerAddress> _addresses = new();
    public IReadOnlyCollection<CustomerAddress> Addresses => _addresses;

    private User() { }

    public static User Create(string email, string passwordHash, string firstName, string lastName, string? phoneNumber = null)
    {
        if (string.IsNullOrWhiteSpace(email)) throw new ArgumentException("Email is required.", nameof(email));
        if (string.IsNullOrWhiteSpace(passwordHash)) throw new ArgumentException("Password hash is required.", nameof(passwordHash));

        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = email.Trim().ToLowerInvariant(),
            NormalizedEmail = email.Trim().ToUpperInvariant(),
            PasswordHash = passwordHash,
            FirstName = firstName.Trim(),
            LastName = lastName.Trim(),
            PhoneNumber = phoneNumber?.Trim(),
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow,
            SecurityStamp = Guid.NewGuid().ToString("N")
        };

        return user;
    }

    public static User CreateCustomerFromPhone(string phoneNumber, string tempPasswordHash)
    {
        if (string.IsNullOrWhiteSpace(phoneNumber)) throw new ArgumentException("PhoneNumber is required.", nameof(phoneNumber));

        var cleanPhone = phoneNumber.Trim();
        var generatedEmail = $"{cleanPhone}@customer.shop.local";

        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = generatedEmail,
            NormalizedEmail = generatedEmail.ToUpperInvariant(),
            PasswordHash = tempPasswordHash,
            FirstName = "کاربر",
            LastName = cleanPhone.Length >= 4 ? cleanPhone[^4..] : cleanPhone,
            PhoneNumber = cleanPhone,
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow,
            SecurityStamp = Guid.NewGuid().ToString("N")
        };

        return user;
    }

    public void UpdateProfile(string firstName, string lastName, string? phoneNumber)
    {
        FirstName = firstName.Trim();
        LastName = lastName.Trim();
        PhoneNumber = phoneNumber?.Trim();
        LastModifiedAtUtc = DateTime.UtcNow;
    }

    public void ChangePassword(string newPasswordHash)
    {
        if (string.IsNullOrWhiteSpace(newPasswordHash)) throw new ArgumentException("Password hash is required.", nameof(newPasswordHash));
        PasswordHash = newPasswordHash;
        SecurityStamp = Guid.NewGuid().ToString("N");
        LastModifiedAtUtc = DateTime.UtcNow;
        RevokeAllRefreshTokens("Password changed");
    }

    public void SetActive(bool isActive)
    {
        IsActive = isActive;
        LastModifiedAtUtc = DateTime.UtcNow;
        if (!isActive)
        {
            RevokeAllRefreshTokens("Account deactivated");
        }
    }

    #region Lockout
    public bool IsLockedOut(DateTime now) => LockoutEndUtc.HasValue && LockoutEndUtc.Value > now;

    public void RecordFailedLogin(DateTime now, int maxFailedAttempts = 5, int lockoutMinutes = 15)
    {
        AccessFailedCount++;
        if (AccessFailedCount >= maxFailedAttempts)
        {
            LockoutEndUtc = now.AddMinutes(lockoutMinutes);
        }
        LastModifiedAtUtc = now;
    }

    public void ResetAccessFailedCount()
    {
        AccessFailedCount = 0;
        LockoutEndUtc = null;
        LastModifiedAtUtc = DateTime.UtcNow;
    }

    public void Unlock()
    {
        AccessFailedCount = 0;
        LockoutEndUtc = null;
        LastModifiedAtUtc = DateTime.UtcNow;
    }
    #endregion

    #region Email Verification
    public string GenerateEmailConfirmationToken(DateTime now, int expiryHours = 24)
    {
        EmailConfirmationToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        EmailConfirmationTokenExpiresAtUtc = now.AddHours(expiryHours);
        LastModifiedAtUtc = now;
        return EmailConfirmationToken;
    }

    public bool ConfirmEmail(string token, DateTime now)
    {
        if (string.IsNullOrWhiteSpace(token) || 
            EmailConfirmationToken != token || 
            !EmailConfirmationTokenExpiresAtUtc.HasValue || 
            EmailConfirmationTokenExpiresAtUtc.Value < now)
        {
            return false;
        }

        EmailConfirmed = true;
        EmailConfirmationToken = null;
        EmailConfirmationTokenExpiresAtUtc = null;
        LastModifiedAtUtc = now;
        return true;
    }
    #endregion

    #region Password Reset
    public string GeneratePasswordResetToken(DateTime now, int expiryHours = 2)
    {
        PasswordResetToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        PasswordResetTokenExpiresAtUtc = now.AddHours(expiryHours);
        LastModifiedAtUtc = now;
        return PasswordResetToken;
    }

    public bool ResetPasswordWithToken(string token, string newPasswordHash, DateTime now)
    {
        if (string.IsNullOrWhiteSpace(token) || 
            PasswordResetToken != token || 
            !PasswordResetTokenExpiresAtUtc.HasValue || 
            PasswordResetTokenExpiresAtUtc.Value < now)
        {
            return false;
        }

        ChangePassword(newPasswordHash);
        PasswordResetToken = null;
        PasswordResetTokenExpiresAtUtc = null;
        LastModifiedAtUtc = now;
        return true;
    }
    #endregion

    #region Roles
    public void AddRole(Guid roleId)
    {
        if (_userRoles.All(r => r.RoleId != roleId))
        {
            _userRoles.Add(new UserRole(Id, roleId));
            LastModifiedAtUtc = DateTime.UtcNow;
        }
    }

    public void RemoveRole(Guid roleId)
    {
        var existing = _userRoles.FirstOrDefault(r => r.RoleId == roleId);
        if (existing is not null)
        {
            _userRoles.Remove(existing);
            LastModifiedAtUtc = DateTime.UtcNow;
        }
    }

    public void SyncRoles(IEnumerable<Guid> roleIds)
    {
        var currentRoleIds = _userRoles.Select(r => r.RoleId).ToList();
        var targetRoleIds = roleIds.Distinct().ToList();

        var toRemove = _userRoles.Where(r => !targetRoleIds.Contains(r.RoleId)).ToList();
        foreach (var r in toRemove)
        {
            _userRoles.Remove(r);
        }

        foreach (var targetId in targetRoleIds)
        {
            if (_userRoles.All(r => r.RoleId != targetId))
            {
                _userRoles.Add(new UserRole(Id, targetId));
            }
        }

        LastModifiedAtUtc = DateTime.UtcNow;
    }
    #endregion

    #region Refresh Tokens & Sessions
    public RefreshToken AddRefreshToken(string token, DateTime expiresAtUtc, string? createdByIp = null)
    {
        var refreshToken = new RefreshToken(Guid.NewGuid(), Id, token, expiresAtUtc, createdByIp);
        _refreshTokens.Add(refreshToken);
        return refreshToken;
    }

    public void RevokeRefreshToken(string token, string? revokedByIp = null, string? replacedByToken = null)
    {
        var existing = _refreshTokens.FirstOrDefault(r => r.Token == token && !r.IsRevoked && !r.IsExpired);
        existing?.Revoke(revokedByIp, replacedByToken);
    }

    public void RevokeRefreshTokenById(Guid tokenId, string? revokedByIp = null)
    {
        var existing = _refreshTokens.FirstOrDefault(r => r.Id == tokenId && !r.IsRevoked && !r.IsExpired);
        existing?.Revoke(revokedByIp);
    }

    public void RevokeAllRefreshTokens(string? revokedByIp = null)
    {
        foreach (var token in _refreshTokens.Where(t => !t.IsRevoked && !t.IsExpired))
        {
            token.Revoke(revokedByIp);
        }
    }
    #endregion
}

using Shop.Domain.Common;

namespace Shop.Domain.Modules.Identity;

public class Role : Entity<Guid>
{
    public string Name { get; private set; } = string.Empty;
    public string NormalizedName { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;

    private readonly List<RolePermission> _permissions = new();
    public IReadOnlyCollection<RolePermission> Permissions => _permissions;

    private Role() { }

    public Role(Guid id, string name, string description = "") : base(id)
    {
        Name = name.Trim();
        NormalizedName = name.Trim().ToUpperInvariant();
        Description = description;
    }

    public void Update(string name, string description)
    {
        Name = name.Trim();
        NormalizedName = name.Trim().ToUpperInvariant();
        Description = description;
    }

    public void AddPermission(string permissionCode)
    {
        if (_permissions.All(p => p.PermissionCode != permissionCode))
        {
            _permissions.Add(new RolePermission(Id, permissionCode));
        }
    }

    public void RemovePermission(string permissionCode)
    {
        var existing = _permissions.FirstOrDefault(p => p.PermissionCode == permissionCode);
        if (existing is not null)
        {
            _permissions.Remove(existing);
        }
    }

    public void SyncPermissions(IEnumerable<string> permissionCodes)
    {
        _permissions.Clear();
        foreach (var code in permissionCodes.Distinct())
        {
            _permissions.Add(new RolePermission(Id, code));
        }
    }
}

public class UserRole : ISoftDeletable
{
    public Guid UserId { get; private set; }
    public Guid RoleId { get; private set; }
    public User User { get; private set; } = null!;
    public Role Role { get; private set; } = null!;

    public bool IsDeleted { get; set; }
    public DateTime? DeletedAtUtc { get; set; }
    public string? DeletedBy { get; set; }

    private UserRole() { }

    public UserRole(Guid userId, Guid roleId)
    {
        UserId = userId;
        RoleId = roleId;
    }
}

public class RefreshToken : Entity<Guid>
{
    public Guid UserId { get; private set; }
    public string Token { get; private set; } = string.Empty;
    public DateTime ExpiresAtUtc { get; private set; }
    public DateTime CreatedAtUtc { get; private set; } = DateTime.UtcNow;
    public string? CreatedByIp { get; private set; }
    public DateTime? RevokedAtUtc { get; private set; }
    public string? RevokedByIp { get; private set; }
    public string? ReplacedByToken { get; private set; }

    public bool IsExpired => DateTime.UtcNow >= ExpiresAtUtc;
    public bool IsRevoked => RevokedAtUtc.HasValue;
    public bool IsActive => !IsRevoked && !IsExpired;

    private RefreshToken() { }

    public RefreshToken(Guid id, Guid userId, string token, DateTime expiresAtUtc, string? createdByIp) : base(id)
    {
        UserId = userId;
        Token = token;
        ExpiresAtUtc = expiresAtUtc;
        CreatedByIp = createdByIp;
        CreatedAtUtc = DateTime.UtcNow;
    }

    public void Revoke(string? revokedByIp = null, string? replacedByToken = null)
    {
        RevokedAtUtc = DateTime.UtcNow;
        RevokedByIp = revokedByIp;
        ReplacedByToken = replacedByToken;
    }
}

public class RolePermission
{
    public Guid RoleId { get; private set; }
    public string PermissionCode { get; private set; } = string.Empty;
    public Role Role { get; private set; } = null!;

    private RolePermission() { }

    public RolePermission(Guid roleId, string permissionCode)
    {
        RoleId = roleId;
        PermissionCode = permissionCode;
    }
}

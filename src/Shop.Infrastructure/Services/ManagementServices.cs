using Microsoft.EntityFrameworkCore;
using Shop.Application.Common;
using Shop.Application.Modules.Identity;
using Shop.Domain.Modules.Identity;
using Shop.Infrastructure.Persistence;

namespace Shop.Infrastructure.Services;

public class UserManagementService : IUserManagementService
{
    private readonly ShopDbContext _context;
    private readonly IPasswordHasherService _passwordHasher;
    private readonly IDateTimeProvider _dateTimeProvider;

    public UserManagementService(
        ShopDbContext context,
        IPasswordHasherService passwordHasher,
        IDateTimeProvider dateTimeProvider)
    {
        _context = context;
        _passwordHasher = passwordHasher;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<Result<PagedList<UserSummaryDto>>> GetUsersPagedAsync(UserFilterParams filter, CancellationToken cancellationToken = default)
    {
        var query = _context.Users
            .Include(u => u.UserRoles)
            .ThenInclude(ur => ur.Role)
            .AsNoTracking();

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var search = filter.Search.Trim().ToUpperInvariant();
            query = query.Where(u => u.NormalizedEmail.Contains(search) || 
                                     u.FirstName.ToUpper().Contains(search) || 
                                     u.LastName.ToUpper().Contains(search));
        }

        if (!string.IsNullOrWhiteSpace(filter.Role))
        {
            var roleName = filter.Role.Trim().ToUpperInvariant();
            query = query.Where(u => u.UserRoles.Any(ur => ur.Role.NormalizedName == roleName));
        }

        if (filter.IsActive.HasValue)
        {
            query = query.Where(u => u.IsActive == filter.IsActive.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var now = _dateTimeProvider.UtcNow;

        var items = await query
            .OrderByDescending(u => u.CreatedAtUtc)
            .Skip((filter.PageNumber - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .Select(u => new UserSummaryDto(
                u.Id,
                u.Email,
                u.FirstName,
                u.LastName,
                u.PhoneNumber,
                u.IsActive,
                u.EmailConfirmed,
                u.LockoutEndUtc.HasValue && u.LockoutEndUtc.Value > now,
                u.CreatedAtUtc,
                u.UserRoles.Select(ur => ur.Role.Name).ToList()))
            .ToListAsync(cancellationToken);

        return new PagedList<UserSummaryDto>(items, totalCount, filter.PageNumber, filter.PageSize);
    }

    public async Task<Result<UserDetailDto>> GetUserByIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await _context.Users
            .Include(u => u.UserRoles)
            .ThenInclude(ur => ur.Role)
            .ThenInclude(r => r.Permissions)
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);

        if (user is null)
        {
            return Error.NotFound("User.NotFound", "User was not found.");
        }

        var now = _dateTimeProvider.UtcNow;
        var roles = user.UserRoles.Select(ur => new RoleDto(
            ur.Role.Id,
            ur.Role.Name,
            ur.Role.Description,
            ur.Role.Permissions.Select(p => p.PermissionCode).ToList())).ToList();

        return new UserDetailDto(
            user.Id,
            user.Email,
            user.FirstName,
            user.LastName,
            user.PhoneNumber,
            user.IsActive,
            user.EmailConfirmed,
            user.IsLockedOut(now),
            user.LockoutEndUtc,
            user.AccessFailedCount,
            user.CreatedAtUtc,
            roles);
    }

    public async Task<Result<Guid>> CreateStaffUserAsync(CreateStaffUserDto request, CancellationToken cancellationToken = default)
    {
        var normalizedEmail = request.Email.Trim().ToUpperInvariant();
        var exists = await _context.Users.AnyAsync(u => u.NormalizedEmail == normalizedEmail, cancellationToken);
        if (exists)
        {
            return Error.Conflict("User.EmailExists", "A user with this email address already exists.");
        }

        var validRoleIds = await _context.Roles
            .Where(r => request.RoleIds.Contains(r.Id))
            .Select(r => r.Id)
            .ToListAsync(cancellationToken);

        if (validRoleIds.Count == 0)
        {
            return Error.Validation("User.InvalidRoles", "At least one valid role must be specified.");
        }

        var passwordHash = _passwordHasher.HashPassword(request.Password);
        var user = User.Create(request.Email, passwordHash, request.FirstName, request.LastName, request.PhoneNumber);

        foreach (var roleId in validRoleIds)
        {
            user.AddRole(roleId);
        }

        _context.Users.Add(user);
        await _context.SaveChangesAsync(cancellationToken);

        return user.Id;
    }

    public async Task<Result> UpdateUserRolesAsync(Guid userId, List<Guid> roleIds, CancellationToken cancellationToken = default)
    {
        var user = await _context.Users
            .Include(u => u.UserRoles)
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);

        if (user is null)
        {
            return Error.NotFound("User.NotFound", "User was not found.");
        }

        var validRoleIds = await _context.Roles
            .Where(r => roleIds.Contains(r.Id))
            .Select(r => r.Id)
            .ToListAsync(cancellationToken);

        user.SyncRoles(validRoleIds);
        await _context.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }

    public async Task<Result> SetUserActiveStatusAsync(Guid userId, bool isActive, CancellationToken cancellationToken = default)
    {
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
        if (user is null)
        {
            return Error.NotFound("User.NotFound", "User was not found.");
        }

        user.SetActive(isActive);
        await _context.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result> UnlockUserAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
        if (user is null)
        {
            return Error.NotFound("User.NotFound", "User was not found.");
        }

        user.Unlock();
        await _context.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}

public class RoleManagementService : IRoleManagementService
{
    private readonly ShopDbContext _context;

    public RoleManagementService(ShopDbContext context)
    {
        _context = context;
    }

    public async Task<Result<IReadOnlyList<RoleDto>>> GetRolesAsync(CancellationToken cancellationToken = default)
    {
        var roles = await _context.Roles
            .Include(r => r.Permissions)
            .OrderBy(r => r.Name)
            .ToListAsync(cancellationToken);

        var dtos = roles.Select(r => new RoleDto(
            r.Id,
            r.Name,
            r.Description,
            r.Permissions.Select(p => p.PermissionCode).ToList())).ToList();

        return dtos;
    }

    public async Task<Result<RoleDto>> GetRoleByIdAsync(Guid roleId, CancellationToken cancellationToken = default)
    {
        var role = await _context.Roles
            .Include(r => r.Permissions)
            .FirstOrDefaultAsync(r => r.Id == roleId, cancellationToken);

        if (role is null)
        {
            return Error.NotFound("Role.NotFound", "Role was not found.");
        }

        return new RoleDto(
            role.Id,
            role.Name,
            role.Description,
            role.Permissions.Select(p => p.PermissionCode).ToList());
    }

    public async Task<Result<Guid>> CreateRoleAsync(CreateRoleDto request, CancellationToken cancellationToken = default)
    {
        var normalized = request.Name.Trim().ToUpperInvariant();
        var exists = await _context.Roles.AnyAsync(r => r.NormalizedName == normalized, cancellationToken);
        if (exists)
        {
            return Error.Conflict("Role.NameExists", "A role with this name already exists.");
        }

        var role = new Role(Guid.NewGuid(), request.Name, request.Description);
        foreach (var p in request.Permissions.Distinct())
        {
            role.AddPermission(p);
        }

        _context.Roles.Add(role);
        await _context.SaveChangesAsync(cancellationToken);

        return role.Id;
    }

    public async Task<Result> UpdateRolePermissionsAsync(Guid roleId, List<string> permissionCodes, CancellationToken cancellationToken = default)
    {
        var role = await _context.Roles
            .Include(r => r.Permissions)
            .FirstOrDefaultAsync(r => r.Id == roleId, cancellationToken);

        if (role is null)
        {
            return Error.NotFound("Role.NotFound", "Role was not found.");
        }

        role.SyncPermissions(permissionCodes);
        await _context.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }

    public Task<Result<IReadOnlyList<PermissionGroupDto>>> GetPermissionsAsync(CancellationToken cancellationToken = default)
    {
        var groups = new List<PermissionGroupDto>
        {
            new("Catalog", new[] { Permissions.Catalog.View, Permissions.Catalog.Manage }),
            new("Inventory", new[] { Permissions.Inventory.View, Permissions.Inventory.Manage }),
            new("Orders", new[] { Permissions.Orders.View, Permissions.Orders.Manage }),
            new("Content", new[] { Permissions.Content.Manage }),
            new("Customers", new[] { Permissions.Customers.View, Permissions.Customers.Manage }),
            new("Users", new[] { Permissions.Users.View, Permissions.Users.Manage }),
            new("Roles", new[] { Permissions.RolesManagement.Manage }),
            new("Settings", new[] { Permissions.Settings.Manage }),
            new("Reports", new[] { Permissions.Reports.View })
        };

        return Task.FromResult<Result<IReadOnlyList<PermissionGroupDto>>>(groups);
    }
}

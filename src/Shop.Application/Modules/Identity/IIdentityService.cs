using Shop.Application.Common;

namespace Shop.Application.Modules.Identity;

public interface IIdentityService
{
    Task<Result<SendOtpResponseDto>> SendOtpAsync(SendOtpRequestDto request, CancellationToken cancellationToken = default);
    Task<Result<AuthResponseDto>> VerifyOtpAsync(VerifyOtpRequestDto request, string? ipAddress = null, CancellationToken cancellationToken = default);
    Task<Result<AuthResponseDto>> RegisterCustomerAsync(RegisterRequestDto request, CancellationToken cancellationToken = default);
    Task<Result<AuthResponseDto>> LoginAsync(LoginRequestDto request, string? ipAddress = null, CancellationToken cancellationToken = default);
    Task<Result> LogoutAsync(string refreshToken, string? ipAddress = null, CancellationToken cancellationToken = default);
    Task<Result<AuthResponseDto>> RefreshTokenAsync(string refreshToken, string? ipAddress = null, CancellationToken cancellationToken = default);
    Task<Result<string>> ForgotPasswordAsync(ForgotPasswordRequestDto request, CancellationToken cancellationToken = default);
    Task<Result> ResetPasswordAsync(ResetPasswordRequestDto request, CancellationToken cancellationToken = default);
    Task<Result> VerifyEmailAsync(VerifyEmailRequestDto request, CancellationToken cancellationToken = default);
    Task<Result<string>> ResendVerificationEmailAsync(string email, CancellationToken cancellationToken = default);
    Task<Result<CurrentUserDto>> GetCurrentUserAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<Result<CurrentUserDto>> UpdateProfileAsync(Guid userId, UpdateProfileRequestDto request, CancellationToken cancellationToken = default);
    Task<Result> ChangePasswordAsync(Guid userId, ChangePasswordRequestDto request, CancellationToken cancellationToken = default);
    Task<Result<IReadOnlyList<UserSessionDto>>> GetUserSessionsAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<Result> RevokeSessionAsync(Guid userId, Guid sessionId, string? ipAddress = null, CancellationToken cancellationToken = default);
    Task<Result> RevokeAllSessionsAsync(Guid userId, string? ipAddress = null, CancellationToken cancellationToken = default);
}

public interface IUserManagementService
{
    Task<Result<PagedList<UserSummaryDto>>> GetUsersPagedAsync(UserFilterParams filter, CancellationToken cancellationToken = default);
    Task<Result<UserDetailDto>> GetUserByIdAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<Result<Guid>> CreateStaffUserAsync(CreateStaffUserDto request, CancellationToken cancellationToken = default);
    Task<Result> UpdateUserRolesAsync(Guid userId, List<Guid> roleIds, CancellationToken cancellationToken = default);
    Task<Result> SetUserActiveStatusAsync(Guid userId, bool isActive, CancellationToken cancellationToken = default);
    Task<Result> UnlockUserAsync(Guid userId, CancellationToken cancellationToken = default);
}

public interface IRoleManagementService
{
    Task<Result<IReadOnlyList<RoleDto>>> GetRolesAsync(CancellationToken cancellationToken = default);
    Task<Result<RoleDto>> GetRoleByIdAsync(Guid roleId, CancellationToken cancellationToken = default);
    Task<Result<Guid>> CreateRoleAsync(CreateRoleDto request, CancellationToken cancellationToken = default);
    Task<Result> UpdateRolePermissionsAsync(Guid roleId, List<string> permissionCodes, CancellationToken cancellationToken = default);
    Task<Result<IReadOnlyList<PermissionGroupDto>>> GetPermissionsAsync(CancellationToken cancellationToken = default);
}

public interface ITokenService
{
    string GenerateAccessToken(Guid userId, string email, IEnumerable<string> roles, IEnumerable<string> permissions);
    string GenerateRefreshToken();
    DateTime GetRefreshTokenExpiry();
}

public interface IPasswordHasherService
{
    string HashPassword(string password);
    bool VerifyPassword(string password, string passwordHash);
}

public interface ICustomerAddressService
{
    Task<Result<IReadOnlyList<CustomerAddressDto>>> GetAddressesAsync(Guid customerId, CancellationToken cancellationToken = default);
    Task<Result<CustomerAddressDto>> GetAddressByIdAsync(Guid customerId, Guid addressId, CancellationToken cancellationToken = default);
    Task<Result<CustomerAddressDto>> CreateAddressAsync(Guid customerId, CreateCustomerAddressRequestDto request, CancellationToken cancellationToken = default);
    Task<Result<CustomerAddressDto>> UpdateAddressAsync(Guid customerId, Guid addressId, UpdateCustomerAddressRequestDto request, CancellationToken cancellationToken = default);
    Task<Result> DeleteAddressAsync(Guid customerId, Guid addressId, CancellationToken cancellationToken = default);
    Task<Result> SetDefaultAddressAsync(Guid customerId, Guid addressId, CancellationToken cancellationToken = default);
}

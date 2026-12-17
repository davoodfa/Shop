namespace Shop.Application.Modules.Identity;

// Authentication & Self-Service
public record SendOtpRequestDto(
    string PhoneNumber);

public record SendOtpResponseDto(
    string PhoneNumber,
    int ExpiresInSeconds,
    string Message);

public record VerifyOtpRequestDto(
    string PhoneNumber,
    string Code);

public record RegisterRequestDto(
    string Email,
    string Password,
    string FirstName,
    string LastName,
    string? PhoneNumber);

public record LoginRequestDto(
    string Email,
    string Password);

public record RefreshTokenRequestDto(
    string RefreshToken);

public record RevokeTokenRequestDto(
    string RefreshToken);

public record ForgotPasswordRequestDto(
    string Email);

public record ResetPasswordRequestDto(
    string Email,
    string Token,
    string NewPassword);

public record VerifyEmailRequestDto(
    string Email,
    string Token);

public record ResendVerificationEmailRequestDto(
    string Email);

public record ChangePasswordRequestDto(
    string CurrentPassword,
    string NewPassword);

public record UpdateProfileRequestDto(
    string FirstName,
    string LastName,
    string? PhoneNumber = null);

public record CustomerAddressDto(
    Guid Id,
    Guid UserId,
    string Title,
    string FullName,
    string PhoneNumber,
    string Country,
    string StateOrProvince,
    string City,
    string StreetLine1,
    string? StreetLine2,
    string PostalCode,
    bool IsDefault,
    DateTime CreatedAtUtc);

public record CreateCustomerAddressRequestDto(
    string FullName,
    string PhoneNumber,
    string StateOrProvince,
    string City,
    string StreetLine1,
    string PostalCode,
    string? Title = null,
    string? StreetLine2 = null,
    string Country = "ایران",
    bool IsDefault = false);

public record UpdateCustomerAddressRequestDto(
    string FullName,
    string PhoneNumber,
    string StateOrProvince,
    string City,
    string StreetLine1,
    string PostalCode,
    string? Title = null,
    string? StreetLine2 = null,
    string Country = "ایران",
    bool IsDefault = false);

public record CurrentUserDto(
    Guid Id,
    string Email,
    string FirstName,
    string LastName,
    string? PhoneNumber,
    bool EmailConfirmed,
    IReadOnlyList<string> Roles,
    IReadOnlyList<string> Permissions);

public record AuthResponseDto(
    string AccessToken,
    string RefreshToken,
    DateTime ExpiresAtUtc,
    CurrentUserDto User);

public record UserSessionDto(
    Guid Id,
    string? CreatedByIp,
    DateTime CreatedAtUtc,
    DateTime ExpiresAtUtc,
    bool IsActive);

// Admin User Management
public record UserSummaryDto(
    Guid Id,
    string Email,
    string FirstName,
    string LastName,
    string? PhoneNumber,
    bool IsActive,
    bool EmailConfirmed,
    bool IsLockedOut,
    DateTime CreatedAtUtc,
    IReadOnlyList<string> Roles);

public record UserDetailDto(
    Guid Id,
    string Email,
    string FirstName,
    string LastName,
    string? PhoneNumber,
    bool IsActive,
    bool EmailConfirmed,
    bool IsLockedOut,
    DateTime? LockoutEndUtc,
    int AccessFailedCount,
    DateTime CreatedAtUtc,
    IReadOnlyList<RoleDto> Roles);

public record CreateStaffUserDto(
    string Email,
    string Password,
    string FirstName,
    string LastName,
    string? PhoneNumber,
    List<Guid> RoleIds);

public record UpdateUserRolesDto(
    List<Guid> RoleIds);

public record SetUserStatusDto(
    bool IsActive);

public record UserFilterParams(
    string? Search = null,
    string? Role = null,
    bool? IsActive = null,
    int PageNumber = 1,
    int PageSize = 20);

// Admin Role & Permission Management
public record RoleDto(
    Guid Id,
    string Name,
    string Description,
    IReadOnlyList<string> Permissions);

public record CreateRoleDto(
    string Name,
    string Description,
    List<string> Permissions);

public record UpdateRolePermissionsDto(
    List<string> Permissions);

public record PermissionGroupDto(
    string Module,
    IReadOnlyList<string> Permissions);

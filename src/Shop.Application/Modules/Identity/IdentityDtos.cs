namespace Shop.Application.Modules.Identity;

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

public record CurrentUserDto(
    Guid Id,
    string Email,
    string FirstName,
    string LastName,
    string? PhoneNumber,
    IReadOnlyList<string> Roles,
    IReadOnlyList<string> Permissions);

public record AuthResponseDto(
    string AccessToken,
    string RefreshToken,
    DateTime ExpiresAtUtc,
    CurrentUserDto User);

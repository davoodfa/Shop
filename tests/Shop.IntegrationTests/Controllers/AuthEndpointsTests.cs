using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using Shop.Api.Common;
using Shop.Application.Modules.Identity;
using Xunit;

namespace Shop.IntegrationTests.Controllers;

public class AuthEndpointsTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public AuthEndpointsTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Register_WithValidData_ShouldReturn200AndAuthTokens()
    {
        var email = $"user_{Guid.NewGuid():N}@example.com";
        var request = new RegisterRequestDto(
            Email: email,
            Password: "SecurePassword123!",
            FirstName: "Ali",
            LastName: "Rezaei",
            PhoneNumber: "09121112233");

        var response = await _client.PostAsJsonAsync("/api/v1/auth/register", request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<ApiResponse<AuthResponseDto>>();
        result.Should().NotBeNull();
        result!.IsSuccess.Should().BeTrue();
        result.Data.Should().NotBeNull();
        result.Data!.AccessToken.Should().NotBeNullOrWhiteSpace();
        result.Data.RefreshToken.Should().NotBeNullOrWhiteSpace();
        result.Data.User.Email.Should().Be(email);
        result.Data.User.Roles.Should().Contain("Customer");
        result.Data.User.EmailConfirmed.Should().BeFalse();
    }

    [Fact]
    public async Task LoginAndLogout_ShouldRevokeToken()
    {
        var email = $"logout_{Guid.NewGuid():N}@example.com";
        var password = "SecurePassword123!";
        var registerRequest = new RegisterRequestDto(email, password, "Mohammad", "Ahmadi", null);
        await _client.PostAsJsonAsync("/api/v1/auth/register", registerRequest);

        // Login
        var loginResponse = await _client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequestDto(email, password));
        loginResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var loginResult = await loginResponse.Content.ReadFromJsonAsync<ApiResponse<AuthResponseDto>>();
        var accessToken = loginResult!.Data!.AccessToken;
        var refreshToken = loginResult.Data.RefreshToken;

        // Logout
        var logoutRequest = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/logout")
        {
            Content = JsonContent.Create(new RevokeTokenRequestDto(refreshToken))
        };
        logoutRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        var logoutResponse = await _client.SendAsync(logoutRequest);
        logoutResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        // Try using the revoked refresh token -> should be rejected with 401
        var refreshResponse = await _client.PostAsJsonAsync("/api/v1/auth/refresh-token", new RefreshTokenRequestDto(refreshToken));
        refreshResponse.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task RefreshToken_WithValidToken_ShouldRotateToken()
    {
        var email = $"refresh_{Guid.NewGuid():N}@example.com";
        var password = "SecurePassword123!";
        var registerRequest = new RegisterRequestDto(email, password, "Mehdi", "Karimi", null);
        var regResponse = await _client.PostAsJsonAsync("/api/v1/auth/register", registerRequest);
        var regResult = await regResponse.Content.ReadFromJsonAsync<ApiResponse<AuthResponseDto>>();
        var originalRefreshToken = regResult!.Data!.RefreshToken;

        var refreshResponse = await _client.PostAsJsonAsync("/api/v1/auth/refresh-token", new RefreshTokenRequestDto(originalRefreshToken));

        refreshResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var refreshResult = await refreshResponse.Content.ReadFromJsonAsync<ApiResponse<AuthResponseDto>>();
        refreshResult!.Data!.RefreshToken.Should().NotBe(originalRefreshToken);
    }

    [Fact]
    public async Task RefreshToken_ReuseOfRevokedToken_ShouldInvalidateAllUserTokens()
    {
        var email = $"reuse_{Guid.NewGuid():N}@example.com";
        var password = "SecurePassword123!";
        var registerRequest = new RegisterRequestDto(email, password, "Reza", "Hosseini", null);
        var regResponse = await _client.PostAsJsonAsync("/api/v1/auth/register", registerRequest);
        var regResult = await regResponse.Content.ReadFromJsonAsync<ApiResponse<AuthResponseDto>>();
        var token1 = regResult!.Data!.RefreshToken;

        // Rotate token1 -> token2
        var rotate1 = await _client.PostAsJsonAsync("/api/v1/auth/refresh-token", new RefreshTokenRequestDto(token1));
        rotate1.StatusCode.Should().Be(HttpStatusCode.OK);
        var rotate1Result = await rotate1.Content.ReadFromJsonAsync<ApiResponse<AuthResponseDto>>();
        var token2 = rotate1Result!.Data!.RefreshToken;

        // Attacker attempts to reuse revoked token1
        var reuseAttack = await _client.PostAsJsonAsync("/api/v1/auth/refresh-token", new RefreshTokenRequestDto(token1));
        reuseAttack.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        // All user tokens including token2 should now be revoked
        var token2Attempt = await _client.PostAsJsonAsync("/api/v1/auth/refresh-token", new RefreshTokenRequestDto(token2));
        token2Attempt.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task AccountLockout_After5ConsecutiveFailedAttempts_ShouldLockAccount()
    {
        var email = $"lockout_{Guid.NewGuid():N}@example.com";
        var password = "SecurePassword123!";
        await _client.PostAsJsonAsync("/api/v1/auth/register", new RegisterRequestDto(email, password, "Navid", "Rad", null));

        // 4 failed attempts -> 401 Unauthorized
        for (int i = 0; i < 4; i++)
        {
            var failedResp = await _client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequestDto(email, "WrongPassword!"));
            failedResp.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }

        // 5th failed attempt -> 403 Forbidden (locked out)
        var lockResp = await _client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequestDto(email, "WrongPassword!"));
        lockResp.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        // Even with the correct password, access is denied while locked
        var correctWhileLocked = await _client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequestDto(email, password));
        correctWhileLocked.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task PasswordReset_Flow_ShouldAllowLoginWithNewPassword()
    {
        var email = $"pwdreset_{Guid.NewGuid():N}@example.com";
        var originalPassword = "OriginalPassword123!";
        await _client.PostAsJsonAsync("/api/v1/auth/register", new RegisterRequestDto(email, originalPassword, "Sara", "Nouri", null));

        // Forgot password
        var forgotResp = await _client.PostAsJsonAsync("/api/v1/auth/forgot-password", new ForgotPasswordRequestDto(email));
        forgotResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var forgotResult = await forgotResp.Content.ReadFromJsonAsync<ApiResponse<string>>();
        var resetToken = forgotResult!.Data!;

        // Reset password
        var newPassword = "BrandNewPassword123!";
        var resetResp = await _client.PostAsJsonAsync("/api/v1/auth/reset-password", new ResetPasswordRequestDto(email, resetToken, newPassword));
        resetResp.StatusCode.Should().Be(HttpStatusCode.OK);

        // Old password fails
        var oldLoginResp = await _client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequestDto(email, originalPassword));
        oldLoginResp.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        // New password succeeds
        var newLoginResp = await _client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequestDto(email, newPassword));
        newLoginResp.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task EmailVerification_Flow_ShouldConfirmEmail()
    {
        var email = $"verify_{Guid.NewGuid():N}@example.com";
        var password = "SecurePassword123!";
        await _client.PostAsJsonAsync("/api/v1/auth/register", new RegisterRequestDto(email, password, "Tina", "Zandi", null));

        // Resend token
        var resendResp = await _client.PostAsJsonAsync("/api/v1/auth/resend-verification-email", new ResendVerificationEmailRequestDto(email));
        resendResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var resendResult = await resendResp.Content.ReadFromJsonAsync<ApiResponse<string>>();
        var token = resendResult!.Data!;

        // Verify
        var verifyResp = await _client.PostAsJsonAsync("/api/v1/auth/verify-email", new VerifyEmailRequestDto(email, token));
        verifyResp.StatusCode.Should().Be(HttpStatusCode.OK);

        // Check me -> EmailConfirmed is true
        var loginResp = await _client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequestDto(email, password));
        var loginResult = await loginResp.Content.ReadFromJsonAsync<ApiResponse<AuthResponseDto>>();
        loginResult!.Data!.User.EmailConfirmed.Should().BeTrue();
    }

    [Fact]
    public async Task Register_WithDuplicateEmail_ShouldReturn409Conflict()
    {
        var email = $"duplicate_{Guid.NewGuid():N}@example.com";
        var password = "SecurePassword123!";
        var req = new RegisterRequestDto(email, password, "Ali", "Mohammadi", null);

        var firstResp = await _client.PostAsJsonAsync("/api/v1/auth/register", req);
        firstResp.StatusCode.Should().Be(HttpStatusCode.OK);

        var secondResp = await _client.PostAsJsonAsync("/api/v1/auth/register", req);
        secondResp.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Register_WithWeakPassword_ShouldReturn400BadRequest()
    {
        var email = $"weakpwd_{Guid.NewGuid():N}@example.com";
        var req = new RegisterRequestDto(email, "123", "Short", "Password", null);

        var response = await _client.PostAsJsonAsync("/api/v1/auth/register", req);
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
}

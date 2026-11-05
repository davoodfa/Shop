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
    }

    [Fact]
    public async Task Register_WithDuplicateEmail_ShouldReturn409Conflict()
    {
        var email = $"duplicate_{Guid.NewGuid():N}@example.com";
        var request = new RegisterRequestDto(
            Email: email,
            Password: "SecurePassword123!",
            FirstName: "Ali",
            LastName: "Rezaei",
            PhoneNumber: null);

        var firstResponse = await _client.PostAsJsonAsync("/api/v1/auth/register", request);
        firstResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var secondResponse = await _client.PostAsJsonAsync("/api/v1/auth/register", request);
        secondResponse.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Login_WithValidCredentials_ShouldReturn200AndTokens()
    {
        var email = $"login_{Guid.NewGuid():N}@example.com";
        var password = "SecurePassword123!";
        var registerRequest = new RegisterRequestDto(
            Email: email,
            Password: password,
            FirstName: "Sara",
            LastName: "Ahmadi",
            PhoneNumber: null);

        await _client.PostAsJsonAsync("/api/v1/auth/register", registerRequest);

        var loginRequest = new LoginRequestDto(Email: email, Password: password);
        var loginResponse = await _client.PostAsJsonAsync("/api/v1/auth/login", loginRequest);

        loginResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await loginResponse.Content.ReadFromJsonAsync<ApiResponse<AuthResponseDto>>();
        result!.IsSuccess.Should().BeTrue();
        result.Data!.AccessToken.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task Login_WithWrongPassword_ShouldReturn401Unauthorized()
    {
        var email = $"wrongpw_{Guid.NewGuid():N}@example.com";
        var registerRequest = new RegisterRequestDto(
            Email: email,
            Password: "SecurePassword123!",
            FirstName: "Sara",
            LastName: "Ahmadi",
            PhoneNumber: null);

        await _client.PostAsJsonAsync("/api/v1/auth/register", registerRequest);

        var loginRequest = new LoginRequestDto(Email: email, Password: "IncorrectPassword999!");
        var loginResponse = await _client.PostAsJsonAsync("/api/v1/auth/login", loginRequest);

        loginResponse.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task RefreshToken_WithValidToken_ShouldRotateToken()
    {
        var email = $"refresh_{Guid.NewGuid():N}@example.com";
        var registerRequest = new RegisterRequestDto(
            Email: email,
            Password: "SecurePassword123!",
            FirstName: "Mehdi",
            LastName: "Karimi",
            PhoneNumber: null);

        var regResponse = await _client.PostAsJsonAsync("/api/v1/auth/register", registerRequest);
        var regResult = await regResponse.Content.ReadFromJsonAsync<ApiResponse<AuthResponseDto>>();
        var originalRefreshToken = regResult!.Data!.RefreshToken;

        var refreshResponse = await _client.PostAsJsonAsync("/api/v1/auth/refresh-token", new RefreshTokenRequestDto(originalRefreshToken));

        refreshResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var refreshResult = await refreshResponse.Content.ReadFromJsonAsync<ApiResponse<AuthResponseDto>>();
        refreshResult!.Data!.RefreshToken.Should().NotBe(originalRefreshToken);
    }

    [Fact]
    public async Task GetCurrentUser_WithoutToken_ShouldReturn401Unauthorized()
    {
        var response = await _client.GetAsync("/api/v1/auth/me");
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetCurrentUser_WithValidToken_ShouldReturn200AndUserProfile()
    {
        var email = $"me_{Guid.NewGuid():N}@example.com";
        var registerRequest = new RegisterRequestDto(
            Email: email,
            Password: "SecurePassword123!",
            FirstName: "Zahra",
            LastName: "Moradi",
            PhoneNumber: "09351234567");

        var regResponse = await _client.PostAsJsonAsync("/api/v1/auth/register", registerRequest);
        var regResult = await regResponse.Content.ReadFromJsonAsync<ApiResponse<AuthResponseDto>>();
        var accessToken = regResult!.Data!.AccessToken;

        var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/auth/me");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        var response = await _client.SendAsync(request);
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var meResult = await response.Content.ReadFromJsonAsync<ApiResponse<CurrentUserDto>>();
        meResult!.IsSuccess.Should().BeTrue();
        meResult.Data!.Email.Should().Be(email);
        meResult.Data.FirstName.Should().Be("Zahra");
        meResult.Data.LastName.Should().Be("Moradi");
    }
}

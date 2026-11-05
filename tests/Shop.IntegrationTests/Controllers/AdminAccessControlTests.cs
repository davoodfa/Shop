using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using Shop.Api.Common;
using Shop.Application.Common;
using Shop.Application.Modules.Identity;
using Xunit;

namespace Shop.IntegrationTests.Controllers;

public class AdminAccessControlTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public AdminAccessControlTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task AdminEndpoints_WithoutToken_ShouldReturn401Unauthorized()
    {
        var response = await _client.GetAsync("/api/v1/admin/users");
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        var rolesResponse = await _client.GetAsync("/api/v1/admin/roles");
        rolesResponse.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task AdminEndpoints_AsCustomer_ShouldReturn403Forbidden()
    {
        // Register customer
        var email = $"customer_{Guid.NewGuid():N}@example.com";
        var password = "CustomerPassword123!";
        var regResp = await _client.PostAsJsonAsync("/api/v1/auth/register", new RegisterRequestDto(email, password, "Normal", "Customer", null));
        var regResult = await regResp.Content.ReadFromJsonAsync<ApiResponse<AuthResponseDto>>();
        var token = regResult!.Data!.AccessToken;

        // Try accessing Admin Users
        var usersRequest = new HttpRequestMessage(HttpMethod.Get, "/api/v1/admin/users");
        usersRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var usersResponse = await _client.SendAsync(usersRequest);

        usersResponse.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        // Try accessing Admin Roles
        var rolesRequest = new HttpRequestMessage(HttpMethod.Get, "/api/v1/admin/roles");
        rolesRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var rolesResponse = await _client.SendAsync(rolesRequest);

        rolesResponse.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task AdminEndpoints_AsSuperAdmin_ShouldReturn200OK()
    {
        // Login as seeded SuperAdmin
        var loginResponse = await _client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequestDto("admin@shop.local", "Admin@123456"));
        loginResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var loginResult = await loginResponse.Content.ReadFromJsonAsync<ApiResponse<AuthResponseDto>>();
        var adminToken = loginResult!.Data!.AccessToken;

        // Get Users list
        var usersRequest = new HttpRequestMessage(HttpMethod.Get, "/api/v1/admin/users");
        usersRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var usersResponse = await _client.SendAsync(usersRequest);

        usersResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var usersResult = await usersResponse.Content.ReadFromJsonAsync<ApiResponse<PagedList<UserSummaryDto>>>();
        usersResult!.IsSuccess.Should().BeTrue();
        usersResult.Data!.Items.Should().NotBeEmpty();

        // Get Roles list
        var rolesRequest = new HttpRequestMessage(HttpMethod.Get, "/api/v1/admin/roles");
        rolesRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var rolesResponse = await _client.SendAsync(rolesRequest);

        rolesResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var rolesResult = await rolesResponse.Content.ReadFromJsonAsync<ApiResponse<IReadOnlyList<RoleDto>>>();
        rolesResult!.Data.Should().Contain(r => r.Name == "SuperAdmin");
        rolesResult.Data.Should().Contain(r => r.Name == "StoreAdmin");
        rolesResult.Data.Should().Contain(r => r.Name == "ProductManager");
        rolesResult.Data.Should().Contain(r => r.Name == "OrderManager");
        rolesResult.Data.Should().Contain(r => r.Name == "InventoryManager");
        rolesResult.Data.Should().Contain(r => r.Name == "ContentManager");
        rolesResult.Data.Should().Contain(r => r.Name == "Customer");

        // Get Permissions list
        var permsRequest = new HttpRequestMessage(HttpMethod.Get, "/api/v1/admin/permissions");
        permsRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var permsResponse = await _client.SendAsync(permsRequest);
        permsResponse.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task SuperAdmin_CanCreateStaffUser_AndUpdateRoles()
    {
        // Login as SuperAdmin
        var loginResponse = await _client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequestDto("admin@shop.local", "Admin@123456"));
        var loginResult = await loginResponse.Content.ReadFromJsonAsync<ApiResponse<AuthResponseDto>>();
        var adminToken = loginResult!.Data!.AccessToken;

        // Get Roles to find ProductManager role
        var rolesReq = new HttpRequestMessage(HttpMethod.Get, "/api/v1/admin/roles");
        rolesReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var rolesResp = await _client.SendAsync(rolesReq);
        var rolesResult = await rolesResp.Content.ReadFromJsonAsync<ApiResponse<IReadOnlyList<RoleDto>>>();
        var productManagerRole = rolesResult!.Data!.First(r => r.Name == "ProductManager");

        // Create Staff User
        var staffEmail = $"productmgr_{Guid.NewGuid():N}@shop.local";
        var createStaffDto = new CreateStaffUserDto(
            Email: staffEmail,
            Password: "ManagerPassword123!",
            FirstName: "Saeed",
            LastName: "Vakili",
            PhoneNumber: "09129998877",
            RoleIds: new List<Guid> { productManagerRole.Id });

        var createReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/users")
        {
            Content = JsonContent.Create(createStaffDto)
        };
        createReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var createResp = await _client.SendAsync(createReq);

        createResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var createResult = await createResp.Content.ReadFromJsonAsync<ApiResponse<Guid>>();
        createResult!.Data.Should().NotBeEmpty();

        // Login as newly created Staff User
        var staffLoginResp = await _client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequestDto(staffEmail, "ManagerPassword123!"));
        staffLoginResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var staffLoginResult = await staffLoginResp.Content.ReadFromJsonAsync<ApiResponse<AuthResponseDto>>();
        staffLoginResult!.Data!.User.Roles.Should().Contain("ProductManager");
    }
}

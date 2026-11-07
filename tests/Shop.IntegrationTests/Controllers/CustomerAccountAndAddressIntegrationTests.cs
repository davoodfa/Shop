using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using Shop.Api.Common;
using Shop.Application.Modules.Identity;
using Xunit;

namespace Shop.IntegrationTests.Controllers;

public class CustomerAccountAndAddressIntegrationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public CustomerAccountAndAddressIntegrationTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    private async Task<(string Token, Guid UserId, string Email)> RegisterAndLoginCustomerAsync(string suffix)
    {
        var email = $"customer_acc_{suffix}@shop.local";
        var pass = "Customer@123456";

        var regResp = await _client.PostAsJsonAsync("/api/v1/auth/register", new RegisterRequestDto(
            Email: email,
            Password: pass,
            FirstName: "کاربر",
            LastName: $"تست_{suffix}",
            PhoneNumber: "09121112233"));
        regResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var regData = (await regResp.Content.ReadFromJsonAsync<ApiResponse<AuthResponseDto>>())!.Data!;

        return (regData.AccessToken, regData.User.Id, email);
    }

    [Fact]
    public async Task CustomerProfile_GetAndPut_ShouldUpdateDetailsCorrectly()
    {
        var suffix = Guid.NewGuid().ToString("N")[..6];
        var (token, userId, _) = await RegisterAndLoginCustomerAsync(suffix);

        // 1. GET /api/v1/auth/me
        var getReq = new HttpRequestMessage(HttpMethod.Get, "/api/v1/auth/me");
        getReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var getResp = await _client.SendAsync(getReq);
        getResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var currentUser = (await getResp.Content.ReadFromJsonAsync<ApiResponse<CurrentUserDto>>())!.Data!;
        currentUser.Id.Should().Be(userId);
        currentUser.FirstName.Should().Be("کاربر");

        // 2. PUT /api/v1/auth/me with updated info
        var updateReq = new HttpRequestMessage(HttpMethod.Put, "/api/v1/auth/me")
        {
            Content = JsonContent.Create(new UpdateProfileRequestDto(
                FirstName: "کیوان",
                LastName: "کریمی",
                PhoneNumber: "09127778899"))
        };
        updateReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var updateResp = await _client.SendAsync(updateReq);
        updateResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var updatedUser = (await updateResp.Content.ReadFromJsonAsync<ApiResponse<CurrentUserDto>>())!.Data!;
        updatedUser.FirstName.Should().Be("کیوان");
        updatedUser.LastName.Should().Be("کریمی");
        updatedUser.PhoneNumber.Should().Be("09127778899");

        // 3. Verify persistence with another GET
        var verifyReq = new HttpRequestMessage(HttpMethod.Get, "/api/v1/auth/me");
        verifyReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var verifyResp = await _client.SendAsync(verifyReq);
        var verifiedUser = (await verifyResp.Content.ReadFromJsonAsync<ApiResponse<CurrentUserDto>>())!.Data!;
        verifiedUser.FirstName.Should().Be("کیوان");
        verifiedUser.LastName.Should().Be("کریمی");
        verifiedUser.PhoneNumber.Should().Be("09127778899");

        // 4. Invalid payload (empty first name) -> 400 Bad Request
        var invalidReq = new HttpRequestMessage(HttpMethod.Put, "/api/v1/auth/me")
        {
            Content = JsonContent.Create(new UpdateProfileRequestDto(
                FirstName: "",
                LastName: "کریمی",
                PhoneNumber: "09127778899"))
        };
        invalidReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var invalidResp = await _client.SendAsync(invalidReq);
        invalidResp.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task CustomerAddress_FullCrudAndDefaultLifecycle_ShouldSucceed()
    {
        var suffix = Guid.NewGuid().ToString("N")[..6];
        var (token, _, _) = await RegisterAndLoginCustomerAsync(suffix);

        // 1. Create first address -> should automatically be marked default
        var createReq1 = new HttpRequestMessage(HttpMethod.Post, "/api/v1/storefront/customer/addresses")
        {
            Content = JsonContent.Create(new CreateCustomerAddressRequestDto(
                Title: "خانه",
                FullName: "علی رضایی",
                PhoneNumber: "09121112233",
                StateOrProvince: "تهران",
                City: "تهران",
                StreetLine1: "خیابان ولیعصر، کوچه نصر، پلاک ۴",
                StreetLine2: "واحد ۲",
                PostalCode: "1939511111",
                IsDefault: false))
        };
        createReq1.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var createResp1 = await _client.SendAsync(createReq1);
        createResp1.StatusCode.Should().Be(HttpStatusCode.OK);
        var address1 = (await createResp1.Content.ReadFromJsonAsync<ApiResponse<CustomerAddressDto>>())!.Data!;
        address1.Title.Should().Be("خانه");
        address1.IsDefault.Should().BeTrue("first address automatically becomes default");

        // 2. Create second address (not default)
        var createReq2 = new HttpRequestMessage(HttpMethod.Post, "/api/v1/storefront/customer/addresses")
        {
            Content = JsonContent.Create(new CreateCustomerAddressRequestDto(
                Title: "محل کار",
                FullName: "علی رضایی",
                PhoneNumber: "09121112233",
                StateOrProvince: "تهران",
                City: "تهران",
                StreetLine1: "میدان ونک، برج نگار",
                StreetLine2: "طبقه ۱۰",
                PostalCode: "1994611111",
                IsDefault: false))
        };
        createReq2.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var createResp2 = await _client.SendAsync(createReq2);
        createResp2.StatusCode.Should().Be(HttpStatusCode.OK);
        var address2 = (await createResp2.Content.ReadFromJsonAsync<ApiResponse<CustomerAddressDto>>())!.Data!;
        address2.IsDefault.Should().BeFalse();

        // 3. List addresses -> returns both
        var listReq = new HttpRequestMessage(HttpMethod.Get, "/api/v1/storefront/customer/addresses");
        listReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var listResp = await _client.SendAsync(listReq);
        listResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var addresses = (await listResp.Content.ReadFromJsonAsync<ApiResponse<IReadOnlyList<CustomerAddressDto>>>())!.Data!;
        addresses.Should().HaveCount(2);

        // 4. Set address 2 as default
        var setDefaultReq = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/storefront/customer/addresses/{address2.Id}/default");
        setDefaultReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var setDefaultResp = await _client.SendAsync(setDefaultReq);
        setDefaultResp.StatusCode.Should().Be(HttpStatusCode.OK);

        // Verify address2 is now default and address1 is not
        var getAddr2Req = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/storefront/customer/addresses/{address2.Id}");
        getAddr2Req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var getAddr2Resp = await _client.SendAsync(getAddr2Req);
        var refreshedAddr2 = (await getAddr2Resp.Content.ReadFromJsonAsync<ApiResponse<CustomerAddressDto>>())!.Data!;
        refreshedAddr2.IsDefault.Should().BeTrue();

        var getAddr1Req = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/storefront/customer/addresses/{address1.Id}");
        getAddr1Req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var getAddr1Resp = await _client.SendAsync(getAddr1Req);
        var refreshedAddr1 = (await getAddr1Resp.Content.ReadFromJsonAsync<ApiResponse<CustomerAddressDto>>())!.Data!;
        refreshedAddr1.IsDefault.Should().BeFalse();

        // 5. Update address 1
        var updateAddrReq = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/storefront/customer/addresses/{address1.Id}")
        {
            Content = JsonContent.Create(new UpdateCustomerAddressRequestDto(
                Title: "خانه پدری",
                FullName: "علی رضایی اصل",
                PhoneNumber: "09121112233",
                StateOrProvince: "تهران",
                City: "تهران",
                StreetLine1: "خیابان شریعتی، کوچه بهار، پلاک ۱۰",
                StreetLine2: null,
                PostalCode: "1939522222",
                IsDefault: false))
        };
        updateAddrReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var updateAddrResp = await _client.SendAsync(updateAddrReq);
        updateAddrResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var updatedAddr1 = (await updateAddrResp.Content.ReadFromJsonAsync<ApiResponse<CustomerAddressDto>>())!.Data!;
        updatedAddr1.Title.Should().Be("خانه پدری");
        updatedAddr1.PostalCode.Should().Be("1939522222");

        // 6. Delete address 2 (the current default) -> address 1 should be promoted to default
        var deleteReq = new HttpRequestMessage(HttpMethod.Delete, $"/api/v1/storefront/customer/addresses/{address2.Id}");
        deleteReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var deleteResp = await _client.SendAsync(deleteReq);
        deleteResp.StatusCode.Should().Be(HttpStatusCode.OK);

        var verifyListReq = new HttpRequestMessage(HttpMethod.Get, "/api/v1/storefront/customer/addresses");
        verifyListReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var verifyListResp = await _client.SendAsync(verifyListReq);
        var remainingList = (await verifyListResp.Content.ReadFromJsonAsync<ApiResponse<IReadOnlyList<CustomerAddressDto>>>())!.Data!;
        remainingList.Should().HaveCount(1);
        remainingList[0].Id.Should().Be(address1.Id);
        remainingList[0].IsDefault.Should().BeTrue("promoted to default after previous default deleted");
    }

    [Fact]
    public async Task CustomerAddress_Authorization_ShouldPreventCrossCustomerAccess()
    {
        var suffixA = Guid.NewGuid().ToString("N")[..6];
        var suffixB = Guid.NewGuid().ToString("N")[..6];
        var (tokenA, _, _) = await RegisterAndLoginCustomerAsync(suffixA);
        var (tokenB, _, _) = await RegisterAndLoginCustomerAsync(suffixB);

        // Customer A creates address
        var createReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/storefront/customer/addresses")
        {
            Content = JsonContent.Create(new CreateCustomerAddressRequestDto(
                Title: "آدرس مشتری الف",
                FullName: "مشتری الف",
                PhoneNumber: "09121112233",
                StateOrProvince: "تهران",
                City: "تهران",
                StreetLine1: "خیابان الف",
                PostalCode: "1939511111"))
        };
        createReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", tokenA);
        var createResp = await _client.SendAsync(createReq);
        createResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var addrA = (await createResp.Content.ReadFromJsonAsync<ApiResponse<CustomerAddressDto>>())!.Data!;

        // Customer B tries to GET Customer A's address -> 404
        var getReqB = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/storefront/customer/addresses/{addrA.Id}");
        getReqB.Headers.Authorization = new AuthenticationHeaderValue("Bearer", tokenB);
        var getRespB = await _client.SendAsync(getReqB);
        getRespB.StatusCode.Should().Be(HttpStatusCode.NotFound);

        // Customer B tries to DELETE Customer A's address -> 404
        var deleteReqB = new HttpRequestMessage(HttpMethod.Delete, $"/api/v1/storefront/customer/addresses/{addrA.Id}");
        deleteReqB.Headers.Authorization = new AuthenticationHeaderValue("Bearer", tokenB);
        var deleteRespB = await _client.SendAsync(deleteReqB);
        deleteRespB.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}

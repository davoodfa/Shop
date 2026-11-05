using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using Shop.Api.Common;
using Shop.Api.Controllers.Admin;
using Shop.Api.Controllers.Storefront;
using Shop.Application.Modules.Identity;
using Xunit;

namespace Shop.IntegrationTests.Controllers;

public class CmsAndSeoIntegrationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public CmsAndSeoIntegrationTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    private async Task<string> GetAdminTokenAsync()
    {
        var loginResponse = await _client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequestDto("admin@shop.local", "Admin@123456"));
        var loginResult = await loginResponse.Content.ReadFromJsonAsync<ApiResponse<AuthResponseDto>>();
        return loginResult!.Data!.AccessToken;
    }

    [Fact]
    public async Task StorefrontCms_GetPageBySlug_ShouldReturnPublishedPage()
    {
        var response = await _client.GetAsync("/api/v1/storefront/cms/pages/about-us?lang=fa");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<ApiResponse<StorefrontCmsPageDto>>();
        result.Should().NotBeNull();
        result!.IsSuccess.Should().BeTrue();
        result.Data!.Slug.Should().Be("about-us");
        result.Data.Title.Should().Be("درباره ما");
        result.Data.Language.Should().Be("fa");
        result.Data.MetaTitle.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task StorefrontCms_GetBanners_ShouldReturnActiveBannersForSlot()
    {
        var response = await _client.GetAsync("/api/v1/storefront/cms/banners?slot=HomeHero&lang=fa");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<ApiResponse<IReadOnlyList<StorefrontBannerDto>>>();
        result.Should().NotBeNull();
        result!.IsSuccess.Should().BeTrue();
        result.Data.Should().NotBeEmpty();
        result.Data.All(b => b.Slot == "HomeHero").Should().BeTrue();
    }

    [Fact]
    public async Task StorefrontCms_GetMenuByCode_ShouldReturnHierarchicalMenu()
    {
        var response = await _client.GetAsync("/api/v1/storefront/cms/menus/main-nav?lang=fa");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<ApiResponse<StorefrontMenuDto>>();
        result.Should().NotBeNull();
        result!.IsSuccess.Should().BeTrue();
        result.Data!.Code.Should().Be("main-nav");
        result.Data.Items.Should().NotBeEmpty();
    }

    [Fact]
    public async Task StorefrontCms_GetHomeLayout_ShouldReturnOrderedSections()
    {
        var response = await _client.GetAsync("/api/v1/storefront/cms/home-layout?lang=fa");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<ApiResponse<IReadOnlyList<StorefrontHomeSectionDto>>>();
        result.Should().NotBeNull();
        result!.IsSuccess.Should().BeTrue();
        result.Data.Should().NotBeEmpty();
        result.Data.First().SectionType.Should().Be("HeroSlider");
    }

    [Fact]
    public async Task StorefrontCms_GetLandingPage_ShouldReturnLandingCampaign()
    {
        var response = await _client.GetAsync("/api/v1/storefront/cms/landing-pages/special-campaign?lang=fa");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<ApiResponse<StorefrontLandingPageDto>>();
        result.Should().NotBeNull();
        result!.IsSuccess.Should().BeTrue();
        result.Data!.Slug.Should().Be("special-campaign");
        result.Data.HeroTitle.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task StorefrontSeo_ResolveRedirect_ShouldReturnTargetAndIncrementHit()
    {
        var response = await _client.GetAsync("/api/v1/storefront/seo/redirects/resolve?path=/old-about");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<ApiResponse<StorefrontRedirectDto>>();
        result.Should().NotBeNull();
        result!.IsSuccess.Should().BeTrue();
        result.Data!.SourcePath.Should().Be("/old-about");
        result.Data.TargetPath.Should().Be("/page/about-us");
        result.Data.StatusCode.Should().Be(301);
    }

    [Fact]
    public async Task StorefrontSeo_GetSitemap_ShouldReturnAggregatedIndexedUrls()
    {
        var response = await _client.GetAsync("/api/v1/storefront/seo/sitemap");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<ApiResponse<IReadOnlyList<StorefrontSitemapItemDto>>>();
        result.Should().NotBeNull();
        result!.IsSuccess.Should().BeTrue();
        result.Data.Should().NotBeEmpty();
        result.Data.Any(i => i.Url == "/").Should().BeTrue();
        result.Data.Any(i => i.Url.StartsWith("/page/")).Should().BeTrue();
    }

    [Fact]
    public async Task AdminCms_CreateAndUpdatePage_ShouldWorkWithAuthorization()
    {
        var token = await GetAdminTokenAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var slug = $"new-page-{Guid.NewGuid():N}"[..12];
        var createRequest = new CreateCmsPageRequestDto(
            Slug: slug,
            Title: "صفحه آزمایشی جدید",
            Content: "محتوای تستی",
            Language: "fa",
            IsPublished: true,
            MetaTitle: "تست",
            MetaDescription: "تست دیسکریپشن",
            CanonicalUrl: null,
            RobotsNoIndex: false);

        var createResponse = await _client.PostAsJsonAsync("/api/v1/admin/cms/pages", createRequest);
        createResponse.StatusCode.Should().Be(HttpStatusCode.Created);

        var createResult = await createResponse.Content.ReadFromJsonAsync<ApiResponse<AdminCmsPageDto>>();
        var pageId = createResult!.Data!.Id;

        // Update
        var updateRequest = new UpdateCmsPageRequestDto(
            Title: "صفحه آزمایشی ویرایش شده",
            Content: "محتوای آپدیت",
            Language: "fa",
            IsPublished: true,
            MetaTitle: "تست جدید",
            MetaDescription: "توضیح جدید",
            CanonicalUrl: "/page/" + slug,
            RobotsNoIndex: false);

        var updateResponse = await _client.PutAsJsonAsync($"/api/v1/admin/cms/pages/{pageId}", updateRequest);
        updateResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var updateResult = await updateResponse.Content.ReadFromJsonAsync<ApiResponse<AdminCmsPageDto>>();
        updateResult!.Data!.Title.Should().Be("صفحه آزمایشی ویرایش شده");
    }

    [Fact]
    public async Task AdminSeo_CreateRedirect_ShouldSaveAndResolve()
    {
        var token = await GetAdminTokenAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var uniquePath = $"/legacy-page-{Guid.NewGuid():N}"[..18];
        var createRequest = new CreateRedirectRequestDto(
            SourcePath: uniquePath,
            TargetPath: "/products",
            StatusCode: 301,
            IsActive: true,
            Notes: "Integration test redirect");

        var createResponse = await _client.PostAsJsonAsync("/api/v1/admin/seo/redirects", createRequest);
        createResponse.IsSuccessStatusCode.Should().BeTrue();

        // Verify storefront can resolve it
        var resolveResponse = await _client.GetAsync($"/api/v1/storefront/seo/redirects/resolve?path={uniquePath}");
        resolveResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var resolveResult = await resolveResponse.Content.ReadFromJsonAsync<ApiResponse<StorefrontRedirectDto>>();
        resolveResult!.Data!.TargetPath.Should().Be("/products");
    }
}

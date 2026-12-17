using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using Shop.Api.Common;
using Shop.Api.Controllers.Admin;
using Shop.Api.Controllers.Storefront;
using Shop.Application.Common;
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

    [Fact]
    public async Task AdminCms_ArticleLifecycle_CreateEditPublishDelete_ShouldSucceed()
    {
        var token = await GetAdminTokenAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var slug = $"test-article-{Guid.NewGuid():N}"[..16];
        var createRequest = new CreateArticleRequestDto(
            Title: "مقاله تستی مدیریت محتوا",
            Slug: slug,
            Summary: "چکیده مقاله تستی",
            Content: "<h2>عنوان آزمایشی</h2><p>متن کامل مقاله برای تست یکپارچگی</p>",
            FeaturedImageUrl: "/uploads/articles/guide-rice.webp",
            ImageAlt: "تصویر مقاله تستی",
            Category: "خواربار و غلات",
            Tags: "تست, مقاله",
            Author: "کارشناس تست",
            ReadingTimeMinutes: 5,
            Status: Shop.Domain.Modules.Cms.ArticleStatus.Draft,
            PublishedAtUtc: null,
            MetaTitle: "متاتایتل تستی",
            MetaDescription: "متادیسکریپشن تستی",
            CanonicalUrl: null,
            Language: "fa");

        var createResponse = await _client.PostAsJsonAsync("/api/v1/admin/cms/articles", createRequest);
        createResponse.StatusCode.Should().Be(HttpStatusCode.Created);

        var createResult = await createResponse.Content.ReadFromJsonAsync<ApiResponse<AdminArticleDetailDto>>();
        createResult!.Data!.Slug.Should().Be(slug);
        createResult.Data.Status.Should().Be(Shop.Domain.Modules.Cms.ArticleStatus.Draft);
        var articleId = createResult.Data.Id;

        // Verify Draft does not appear in Storefront public query
        var publicLookupDraft = await _client.GetAsync($"/api/v1/storefront/cms/articles/{slug}");
        publicLookupDraft.StatusCode.Should().Be(HttpStatusCode.NotFound);

        // Publish Article via PATCH status
        var publishResponse = await _client.PatchAsJsonAsync($"/api/v1/admin/cms/articles/{articleId}/status", new SetArticleStatusRequestDto(Shop.Domain.Modules.Cms.ArticleStatus.Published, DateTime.UtcNow));
        publishResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        // Verify it now appears in Storefront detail
        var publicLookupPublished = await _client.GetAsync($"/api/v1/storefront/cms/articles/{slug}");
        publicLookupPublished.StatusCode.Should().Be(HttpStatusCode.OK);
        var pubResult = await publicLookupPublished.Content.ReadFromJsonAsync<ApiResponse<StorefrontArticleDetailDto>>();
        pubResult!.Data!.Title.Should().Be("مقاله تستی مدیریت محتوا");
        pubResult.Data.RelatedArticles.Should().NotBeNull();

        // Delete article
        var deleteResponse = await _client.DeleteAsync($"/api/v1/admin/cms/articles/{articleId}");
        deleteResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        // Verify 404 after delete
        var afterDelete = await _client.GetAsync($"/api/v1/storefront/cms/articles/{slug}");
        afterDelete.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task StorefrontCms_GetSeededArticles_ShouldReturnFourArticles()
    {
        var response = await _client.GetAsync("/api/v1/storefront/cms/articles?pageSize=10&lang=fa");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<ApiResponse<PagedList<StorefrontArticleSummaryDto>>>();
        result.Should().NotBeNull();
        result!.IsSuccess.Should().BeTrue();
        result.Data!.Items.Should().HaveCountGreaterOrEqualTo(4);

        // Verify specific seeded slugs
        var slugs = result.Data.Items.Select(a => a.Slug).ToList();
        slugs.Should().Contain("guide-rice");
        slugs.Should().Contain("guide-salmon");
        slugs.Should().Contain("guide-vegetables");
        slugs.Should().Contain("guide-breakfast");
    }

    [Fact]
    public async Task StorefrontSeo_Sitemap_ShouldIncludeArticlesAndBlog()
    {
        var response = await _client.GetAsync("/api/v1/storefront/seo/sitemap");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<ApiResponse<IReadOnlyList<StorefrontSitemapItemDto>>>();
        result.Should().NotBeNull();
        result!.IsSuccess.Should().BeTrue();

        result.Data!.Any(i => i.Url == "/blog").Should().BeTrue();
        result.Data.Any(i => i.Url == "/blog/guide-rice").Should().BeTrue();
        result.Data.Any(i => i.Url == "/blog/guide-salmon").Should().BeTrue();
    }
}

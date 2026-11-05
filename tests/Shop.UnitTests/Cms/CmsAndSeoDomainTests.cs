using FluentAssertions;
using Shop.Domain.Modules.Cms;
using Shop.Domain.Modules.Seo;
using Xunit;

namespace Shop.UnitTests.Cms;

public class CmsAndSeoDomainTests
{
    [Fact]
    public void CmsPage_Create_ShouldInitializeCorrectly()
    {
        var page = CmsPage.Create(
            slug: "About-US",
            title: "درباره ما",
            content: "محتوای صفحه درباره ما",
            language: "FA",
            isPublished: true,
            metaTitle: "درباره ما | فروشگاه",
            metaDescription: "توضیحات سئو");

        page.Slug.Should().Be("about-us");
        page.Title.Should().Be("درباره ما");
        page.Language.Should().Be("fa");
        page.IsPublished.Should().BeTrue();
        page.PublishedAtUtc.Should().NotBeNull();
        page.MetaTitle.Should().Be("درباره ما | فروشگاه");
    }

    [Fact]
    public void CmsPage_Update_ShouldUpdatePropertiesAndLanguage()
    {
        var page = CmsPage.Create("terms", "قوانین", "متن اولیه", "fa", true);
        page.Update("قوانین جدید", "متن جدید", "عنوان متاتگ", "توضیح متاتگ", "/page/terms", false, "en");

        page.Title.Should().Be("قوانین جدید");
        page.Content.Should().Be("متن جدید");
        page.Language.Should().Be("en");
        page.UpdatedAtUtc.Should().NotBeNull();
    }

    [Fact]
    public void Banner_IsCurrentlyActive_ShouldValidateTimeWindow()
    {
        var now = DateTime.UtcNow;
        var activeBanner = Banner.Create(
            "تخفیف بهاره", null, "https://img.com/b.jpg", "/p", "HomeHero", 1,
            now.AddDays(-1), now.AddDays(5), true, "fa");

        var expiredBanner = Banner.Create(
            "تخفیف زمستانه", null, "https://img.com/b.jpg", "/p", "HomeHero", 2,
            now.AddDays(-10), now.AddDays(-2), true, "fa");

        var inactiveBanner = Banner.Create(
            "تخفیف غیرفعال", null, "https://img.com/b.jpg", "/p", "HomeHero", 3,
            now.AddDays(-1), now.AddDays(5), false, "fa");

        activeBanner.IsCurrentlyActive(now).Should().BeTrue();
        expiredBanner.IsCurrentlyActive(now).Should().BeFalse();
        inactiveBanner.IsCurrentlyActive(now).Should().BeFalse();
    }

    [Fact]
    public void Menu_AddItem_ShouldManageMenuTree()
    {
        var menu = Menu.Create("main-nav", "منوی اصلی", "fa");
        var home = menu.AddItem("صفحه اصلی", "/", null, "mdi-home", "_self", 1);
        var products = menu.AddItem("محصولات", "/products", null, "mdi-shopping", "_self", 2);

        menu.Items.Should().HaveCount(2);
        home.Title.Should().Be("صفحه اصلی");
        home.MenuId.Should().Be(menu.Id);

        menu.RemoveItem(home.Id);
        menu.Items.Should().HaveCount(1);
        menu.Items.First().Id.Should().Be(products.Id);
    }

    [Fact]
    public void UrlRedirect_ShouldNormalizePathsAndTrackHits()
    {
        var redirect = UrlRedirect.Create("OLD-URL/", "new-url/", 301, true, "Test redirect");

        redirect.SourcePath.Should().Be("/old-url");
        redirect.TargetPath.Should().Be("/new-url");
        redirect.HitsCount.Should().Be(0);

        var now = DateTime.UtcNow;
        redirect.RecordHit(now);

        redirect.HitsCount.Should().Be(1);
        redirect.LastAccessedAtUtc.Should().Be(now);
    }

    [Fact]
    public void SeoTemplate_Apply_ShouldReplaceTokensAccurately()
    {
        var template = SeoTemplate.Create(
            "Product",
            "خرید {ProductName} با بهترین قیمت در {StoreName}",
            "بررسی تخصصی و مشخصات {ProductName}. ارسال سریع.",
            "خرید {ProductName}",
            null,
            "fa");

        var tokens = new Dictionary<string, string>
        {
            ["ProductName"] = "گوشی هوشمند سامسونگ S24",
            ["StoreName"] = "فروشگاه مدرن"
        };

        var (title, desc) = template.Apply(tokens);

        title.Should().Be("خرید گوشی هوشمند سامسونگ S24 با بهترین قیمت در فروشگاه مدرن");
        desc.Should().Be("بررسی تخصصی و مشخصات گوشی هوشمند سامسونگ S24. ارسال سریع.");
    }

    [Fact]
    public void SitemapEntry_Priority_ShouldBeClampedBetweenZeroAndOne()
    {
        var highEntry = SitemapEntry.Create("/test-high", 1.5m, "daily");
        var lowEntry = SitemapEntry.Create("/test-low", -0.5m, "daily");

        highEntry.Priority.Should().Be(1.0m);
        lowEntry.Priority.Should().Be(0.0m);
    }
}

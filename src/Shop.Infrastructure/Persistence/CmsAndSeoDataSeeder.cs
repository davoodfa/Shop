using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Shop.Domain.Common;
using Shop.Domain.Modules.Cms;
using Shop.Domain.Modules.Seo;

namespace Shop.Infrastructure.Persistence;

public static class CmsAndSeoDataSeeder
{
    public static async Task SeedAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ShopDbContext>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("CmsAndSeoDataSeeder");

        try
        {
            // 1. Seed CMS Pages
            if (!await context.CmsPages.AnyAsync())
            {
                logger.LogInformation("Seeding CMS Pages...");
                var pages = new List<CmsPage>
                {
                    CmsPage.Create(
                        slug: "about-us",
                        title: "درباره ما",
                        content: "# درباره فروشگاه آنلاین ما\n\nما با هدف ارائه برترین محصولات با اصالت کالا، بهترین قیمت و ارسال سریع شروع به فعالیت نمودیم. رضایت شما هدف اصلی ماست.",
                        language: "fa",
                        isPublished: true,
                        metaTitle: "درباره ما | فروشگاه اینترنتی مدرن",
                        metaDescription: "با تاریخچه، مأموریت و ارزش‌های سازمانی فروشگاه مدرن آشنا شوید."),
                    CmsPage.Create(
                        slug: "privacy-policy",
                        title: "حریم خصوصی",
                        content: "# سیاست حفظ حریم خصوصی\n\nفروشگاه به حریم شخصی کاربران نهایت احترام را می‌گذارد و اطلاعات شما در بالاترین سطح امنیت نگهداری می‌شوند.",
                        language: "fa",
                        isPublished: true,
                        metaTitle: "سیاست حفظ حریم خصوصی | فروشگاه اینترنتی مدرن",
                        metaDescription: "اطلاعات نحوه جمع‌آوری، استفاده و محافظت از داده‌های کاربران."),
                    CmsPage.Create(
                        slug: "terms",
                        title: "قوانین و مقررات",
                        content: "# شرایط و قوانین استفاده\n\nورود کاربران به وب‌سایت و ثبت سفارش به معنای آگاهی کامل و پذیرفتن شرایط و قوانین فروشگاه است.",
                        language: "fa",
                        isPublished: true,
                        metaTitle: "شرایط و قوانین استفاده | فروشگاه اینترنتی مدرن",
                        metaDescription: "قوانین ثبت سفارش، شیوه‌های پرداخت، ضمانت بازگشت و حقوق مشتریان."),
                    CmsPage.Create(
                        slug: "faq",
                        title: "پرسش‌های متداول",
                        content: "# پرسش‌های متداول\n\n### سفارش من کی ارسال می‌شود؟\nسفارشات شهر تهران ظرف ۲۴ ساعت و سایر شهرها بین ۲ تا ۳ روز کاری تحویل می‌گردند.\n\n### شرایط بازگشت کالا چیست؟\nتا ۷ روز پس از دریافت کالا امکان مرجوعی بدون قید و شرط طبق قوانین وجود دارد.",
                        language: "fa",
                        isPublished: true,
                        metaTitle: "پرسش‌های متداول (FAQ) | فروشگاه اینترنتی مدرن",
                        metaDescription: "پاسخ به متداول‌ترین سوالات درباره پرداخت، ارسال، گارانتی و پیگیری سفارش."),

                    // English versions for multilingual support
                    CmsPage.Create(
                        slug: "about-us",
                        title: "About Us",
                        content: "# About Modern Shop\n\nWe provide genuine premium products with expedited delivery and customer guarantee.",
                        language: "en",
                        isPublished: true,
                        metaTitle: "About Us | Modern Online Shop",
                        metaDescription: "Learn more about our mission, vision and original products guarantee."),
                    CmsPage.Create(
                        slug: "privacy-policy",
                        title: "Privacy Policy",
                        content: "# Privacy Policy\n\nWe respect your personal privacy and secure your data using modern standards.",
                        language: "en",
                        isPublished: true,
                        metaTitle: "Privacy Policy | Modern Online Shop",
                        metaDescription: "Details about data privacy and user data protection policies.")
                };

                foreach (var page in pages)
                {
                    page.SetProvenance(DataOrigin.System, null, isProtected: true);
                }

                await context.CmsPages.AddRangeAsync(pages);
                await context.SaveChangesAsync();
            }

            // 2. Seed Banners
            if (!await context.Banners.AnyAsync())
            {
                logger.LogInformation("Seeding Banners...");
                var banners = new List<Banner>
                {
                    Banner.Create(
                        title: "جشنواره فصل جدید",
                        subtitle: "تا ۵۰٪ تخفیف روی منتخب کالاهای پرطرفدار",
                        imageUrl: "https://images.unsplash.com/photo-1607082348824-0a96f2a4b9da?auto=format&fit=crop&w=1200&q=80",
                        linkUrl: "/products",
                        slot: "HomeHero",
                        displayOrder: 1,
                        language: "fa"),
                    Banner.Create(
                        title: "تکنولوژی و لوازم هوشمند",
                        subtitle: "جدیدترین گجت‌ها با گارانتی معتبر",
                        imageUrl: "https://images.unsplash.com/photo-1519389950473-47ba0277781c?auto=format&fit=crop&w=1200&q=80",
                        linkUrl: "/c/digital",
                        slot: "HomeHero",
                        displayOrder: 2,
                        language: "fa"),
                    Banner.Create(
                        title: "ارسال رایگان برای خریدهای بالای ۲ میلیون تومان",
                        subtitle: "به سراسر کشور با بسته‌بندی ایمن و اکسپرس",
                        imageUrl: "https://images.unsplash.com/photo-1526304640581-d334cdbbf45e?auto=format&fit=crop&w=1200&q=80",
                        linkUrl: "/products",
                        slot: "HomeMid",
                        displayOrder: 1,
                        language: "fa"),

                    // English banners
                    Banner.Create(
                        title: "Seasonal Mega Sale",
                        subtitle: "Up to 50% discount on featured products",
                        imageUrl: "https://images.unsplash.com/photo-1607082348824-0a96f2a4b9da?auto=format&fit=crop&w=1200&q=80",
                        linkUrl: "/products",
                        slot: "HomeHero",
                        displayOrder: 1,
                        language: "en")
                };

                foreach (var banner in banners)
                {
                    banner.SetProvenance(DataOrigin.DemoSeed);
                }

                await context.Banners.AddRangeAsync(banners);
                await context.SaveChangesAsync();
            }

            // 3. Seed Menus
            if (!await context.Menus.AnyAsync())
            {
                logger.LogInformation("Seeding Menus...");
                var headerMenu = Menu.Create("main-nav", "منوی اصلی سربرگ", "fa");
                headerMenu.AddItem("صفحه اصلی", "/", null, "mdi-home", "_self", 1);
                headerMenu.AddItem("محصولات", "/products", null, "mdi-shopping", "_self", 2);
                headerMenu.AddItem("درباره ما", "/page/about-us", null, "mdi-information", "_self", 3);
                headerMenu.AddItem("تماس با ما", "/contact", null, "mdi-phone", "_self", 4);

                var footerQuickLinks = Menu.Create("footer-quick-links", "لینک‌های سریع پاورقی", "fa");
                footerQuickLinks.AddItem("همه محصولات", "/products", null, null, "_self", 1);
                footerQuickLinks.AddItem("پیگیری سفارشات", "/profile/orders", null, null, "_self", 2);
                footerQuickLinks.AddItem("سبد خرید", "/cart", null, null, "_self", 3);

                var footerSupport = Menu.Create("footer-support", "راهنمایی و پشتیبانی", "fa");
                footerSupport.AddItem("پرسش‌های متداول", "/page/faq", null, null, "_self", 1);
                footerSupport.AddItem("قوانین و مقررات", "/page/terms", null, null, "_self", 2);
                footerSupport.AddItem("حفظ حریم خصوصی", "/page/privacy-policy", null, null, "_self", 3);

                // English menu
                var enMenu = Menu.Create("main-nav", "Main Navigation", "en");
                enMenu.AddItem("Home", "/", null, null, "_self", 1);
                enMenu.AddItem("Products", "/products", null, null, "_self", 2);
                enMenu.AddItem("About Us", "/page/about-us", null, null, "_self", 3);
                enMenu.AddItem("Contact", "/contact", null, null, "_self", 4);

                await context.Menus.AddRangeAsync(headerMenu, footerQuickLinks, footerSupport, enMenu);
                await context.SaveChangesAsync();
            }

            // 4. Seed Home Sections
            if (!await context.HomeSections.AnyAsync())
            {
                logger.LogInformation("Seeding Home Sections...");
                var sections = new List<HomeSection>
                {
                    HomeSection.Create("HeroSlider", "اسلایدر اصلی صفحه اول", "اسلایدر بنرهای پیشنهادی و جشنواره", "{}", 1, true, "fa"),
                    HomeSection.Create("FeaturesGrid", "مزایای فروشگاه", "ارسال اکسپرس، ضمانت اصل بودن، پشتیبانی ۲۴/۷", "{}", 2, true, "fa"),
                    HomeSection.Create("FeaturedCategories", "دسته‌بندی‌های محبوب", "دسترسی سریع به گروه‌های کالایی", "{}", 3, true, "fa"),
                    HomeSection.Create("ProductCarousel", "جدیدترین محصولات", "تازه‌ترین محصولات عرضه‌شده در فروشگاه", "{\"source\":\"newest\",\"limit\":8}", 4, true, "fa"),
                    HomeSection.Create("BannerGrid", "بنرهای میانی تبلیغاتی", "بنرهای اطلاع‌رسانی ارسال و شگفت‌انگیزها", "{\"slot\":\"HomeMid\"}", 5, true, "fa")
                };

                foreach (var sec in sections)
                {
                    sec.SetProvenance(DataOrigin.DemoSeed);
                }

                await context.HomeSections.AddRangeAsync(sections);
                await context.SaveChangesAsync();
            }

            // 5. Seed Landing Pages
            if (!await context.LandingPages.AnyAsync())
            {
                logger.LogInformation("Seeding Landing Pages...");
                var landing = LandingPage.Create(
                    slug: "special-campaign",
                    title: "کمپین شگفت‌انگیز پاییزه",
                    language: "fa",
                    heroTitle: "شگفت‌انگیزترین تخفیف‌های سال را از دست ندهید!",
                    heroSubtitle: "تا سقف ۷۰٪ تخفیف روی صدها قلم کالای منتخب دیجیتال و پوشاک با ارسال رایگان",
                    heroImageUrl: "https://images.unsplash.com/photo-1472851294608-062f824d29cc?auto=format&fit=crop&w=1200&q=80",
                    ctaText: "مشاهده و خرید شگفت‌انگیزها",
                    ctaUrl: "/products",
                    contentHtml: "<div class='text-center py-8'><h2 class='text-2xl font-bold mb-4'>مهلت محدود تا پایان این هفته!</h2><p class='text-gray-600'>تمامی محصولات این کمپین دارای ضمانت بازگشت ۷ روزه و اصالت فیزیکی هستند.</p></div>",
                    isPublished: true,
                    metaTitle: "کمپین شگفت‌انگیز پاییزه | تخفیف‌های استثنایی فروشگاه مدرن",
                    metaDescription: "فرصت خرید تخفیف‌دار انواع کالا با تضمین کمترین قیمت در جشنواره ویژه.");

                await context.LandingPages.AddAsync(landing);
                await context.SaveChangesAsync();
            }

            // 6. Seed URL Redirects
            if (!await context.UrlRedirects.AnyAsync())
            {
                logger.LogInformation("Seeding URL Redirects...");
                var redirects = new List<UrlRedirect>
                {
                    UrlRedirect.Create("/old-about", "/page/about-us", 301, true, "Old about page migrated"),
                    UrlRedirect.Create("/privacy", "/page/privacy-policy", 301, true, "Privacy shortcut"),
                    UrlRedirect.Create("/terms-and-conditions", "/page/terms", 301, true, "Legacy terms URL"),
                    UrlRedirect.Create("/support", "/page/faq", 302, true, "Temporary support redirect")
                };

                await context.UrlRedirects.AddRangeAsync(redirects);
                await context.SaveChangesAsync();
            }

            // 7. Seed SEO Templates & Metadata
            if (!await context.SeoTemplates.AnyAsync())
            {
                logger.LogInformation("Seeding SEO Templates...");
                var templates = new List<SeoTemplate>
                {
                    SeoTemplate.Create("Global", "{Title} | فروشگاه اینترنتی مدرن", "{Description}", "خرید آنلاین, فروشگاه اینترنتی, تضمین کیفیت", null, "fa"),
                    SeoTemplate.Create("Product", "خرید و قیمت {Title} | ارسال اکسپرس", "مشخصات، بررسی قیمت و خرید آنلاین {Title} با گارانتی اصالت کالا و ارسال سریع.", "خرید {Title}, قیمت {Title}", null, "fa"),
                    SeoTemplate.Create("Category", "خرید انواع {Title} با بهترین قیمت", "مشاهده مشخصات و خرید آنلاین جدیدترین مدل‌های {Title} با ارسال فوری و تخفیف روزانه.", "دسته بندی {Title}, خرید {Title}", null, "fa"),
                    SeoTemplate.Create("Page", "{Title} | فروشگاه مدرن", "{Description}", null, null, "fa"),

                    // English template
                    SeoTemplate.Create("Global", "{Title} | Modern Online Shop", "{Description}", "online shopping, best prices", null, "en"),
                    SeoTemplate.Create("Product", "Buy {Title} Online | Best Price Guarantee", "Check out {Title} with best price, quick delivery and customer satisfaction.", "buy {Title}", null, "en")
                };

                await context.SeoTemplates.AddRangeAsync(templates);
                await context.SaveChangesAsync();
            }

            // 8. Seed Sitemap Entries
            if (!await context.SitemapEntries.AnyAsync())
            {
                logger.LogInformation("Seeding Sitemap Entries...");
                var entries = new List<SitemapEntry>
                {
                    SitemapEntry.Create("/", 1.0m, "daily", true, true),
                    SitemapEntry.Create("/products", 0.9m, "daily", true, true),
                    SitemapEntry.Create("/contact", 0.6m, "monthly", true, true)
                };

                await context.SitemapEntries.AddRangeAsync(entries);
                await context.SaveChangesAsync();
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "An error occurred while seeding CMS and SEO data.");
        }
    }
}

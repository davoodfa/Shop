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
                        title: "طراوت و تازگی مواد غذایی، هر روز در خانه شما",
                        subtitle: "ارسال اکسپرس زیر ۲ ساعت در تهران با تازه‌چین",
                        imageUrl: "/uploads/banners/banner-hero-fresh.webp",
                        linkUrl: "/products",
                        slot: "HomeHero",
                        displayOrder: 1,
                        language: "fa"),
                    Banner.Create(
                        title: "جشنواره تخفیف‌های پروتئین و لبنیات",
                        subtitle: "تا ۳۰٪ تخفیف روی منتخب محصولات کاله، میهن و پگاه",
                        imageUrl: "/uploads/banners/banner-hero-discount.webp",
                        linkUrl: "/c/dairy-and-eggs",
                        slot: "HomeHero",
                        displayOrder: 2,
                        language: "fa"),
                    Banner.Create(
                        title: "میوه و سبزیجات تازه دستچین روز",
                        subtitle: "ضمانت ۱۰۰٪ سلامت، تازگی و بازگشت بی‌قیدوشرط کالا",
                        imageUrl: "/uploads/banners/banner-mid-fruits.webp",
                        linkUrl: "/c/fresh-fruits",
                        slot: "HomeMid",
                        displayOrder: 1,
                        language: "fa"),
                    Banner.Create(
                        title: "خرید آسان خواربار و مایحتاج روزانه خانه",
                        subtitle: "بهترین قیمت برنج طارم، روغن، پاستا و شوینده‌ها",
                        imageUrl: "/uploads/banners/banner-mid-pantry.webp",
                        linkUrl: "/c/rice-and-grains",
                        slot: "HomeMid",
                        displayOrder: 2,
                        language: "fa"),

                    // English banners
                    Banner.Create(
                        title: "Fresh Farm Groceries Delivered Daily",
                        subtitle: "Express 2-hour delivery on fresh produce and pantry staples",
                        imageUrl: "/uploads/banners/banner-hero-fresh.webp",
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
                    HomeSection.Create("BannerGrid", "بنرهای میانی تبلیغاتی", "بنرهای اطلاع‌رسانی ارسال و شگفت‌انگیزها", "{\"slot\":\"HomeMid\"}", 5, true, "fa"),
                    HomeSection.Create("Magazine", "خواندنی‌ها و راهنماهای فروشگاه", "مجله سبک زندگی و سلامت • راهنمای خرید هوشمندانه", "{\"limit\":4,\"mode\":\"latest\",\"category\":\"\",\"layout\":\"grid\",\"badgeText\":\"مجله سبک زندگی و سلامت\"}", 7, true, "fa"),
                    HomeSection.Create("ColdChain", "سفارش شما چگونه خنک و تازه به دستتان می‌رسد؟", "ناوگان یخچال‌دار و زنجیره سرمایش", "{\"description\":\"تمامی اقلام پروتئینی، بستنی، فرآورده‌های شیری و گوشتی در بسته‌بندی‌های ایزوله حرارتی با یخ خشک اختصاصی و با خودروهای مجهز به یخچال حمل می‌شوند تا تازگی محصول همانند لحظه خروج از خط تولید حفظ شود.\",\"badgeText\":\"ناوگان یخچال‌دار و زنجیره سرمایش\",\"ctaText\":\"شروع خرید سوپرمارکتی\",\"ctaUrl\":\"/products\",\"bgStyle\":\"dark\",\"icon\":\"mdi-truck-snowflake\"}", 8, true, "fa")
                };

                foreach (var sec in sections)
                {
                    sec.SetProvenance(DataOrigin.DemoSeed);
                }

                await context.HomeSections.AddRangeAsync(sections);
                await context.SaveChangesAsync();
            }
            else
            {
                // Ensure ColdChain and Magazine exist even if other sections were previously seeded
                if (!await context.HomeSections.AnyAsync(s => s.SectionType == "ColdChain"))
                {
                    var coldChainSection = HomeSection.Create(
                        "ColdChain",
                        "سفارش شما چگونه خنک و تازه به دستتان می‌رسد؟",
                        "ناوگان یخچال‌دار و زنجیره سرمایش",
                        "{\"description\":\"تمامی اقلام پروتئینی، بستنی، فرآورده‌های شیری و گوشتی در بسته‌بندی‌های ایزوله حرارتی با یخ خشک اختصاصی و با خودروهای مجهز به یخچال حمل می‌شوند تا تازگی محصول همانند لحظه خروج از خط تولید حفظ شود.\",\"badgeText\":\"ناوگان یخچال‌دار و زنجیره سرمایش\",\"ctaText\":\"شروع خرید سوپرمارکتی\",\"ctaUrl\":\"/products\",\"bgStyle\":\"dark\",\"icon\":\"mdi-truck-snowflake\"}",
                        8,
                        true,
                        "fa");
                    coldChainSection.SetProvenance(DataOrigin.System, null, isProtected: false);
                    await context.HomeSections.AddAsync(coldChainSection);
                    await context.SaveChangesAsync();
                }

                if (!await context.HomeSections.AnyAsync(s => s.SectionType == "Magazine"))
                {
                    var magazineSection = HomeSection.Create(
                        "Magazine",
                        "خواندنی‌ها و راهنماهای فروشگاه",
                        "مجله سبک زندگی و سلامت • راهنمای خرید هوشمندانه",
                        "{\"limit\":4,\"mode\":\"latest\",\"category\":\"\",\"layout\":\"grid\",\"badgeText\":\"مجله سبک زندگی و سلامت\"}",
                        7,
                        true,
                        "fa");
                    magazineSection.SetProvenance(DataOrigin.System, null, isProtected: false);
                    await context.HomeSections.AddAsync(magazineSection);
                    await context.SaveChangesAsync();
                }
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

            // 9. Seed Magazine Articles
            logger.LogInformation("Ensuring sample Magazine Articles...");
            var sampleArticles = new List<Article>
            {
                Article.Create(
                    title: "راهنمای جامع خرید و پخت برنج اصیل ایرانی",
                    slug: "guide-rice",
                    summary: "بررسی تفاوت‌های برنج طارم، هاشمی و دمسیاه شمال و رازهای قد کشیدن برنج مجلسی ایرانی.",
                    content: @"<h2>مقدمه: چرا برنج ایرانی جایگاهی بی‌بدیل دارد؟</h2>
<p>برنج به عنوان ستون اصلی سفره‌های ایرانی، نقشی فراتر از یک وعده غذایی ساده ایفا می‌کند. عطر دل‌انگیز، قد کشیدن دانه پس از پخت و طعم طبیعی و مطبوع، ویژگی‌هایی هستند که برنج بومی شمال ایران (به‌ویژه شالیزارهای مازندران و گیلان) را در سراسر جهان متمایز ساخته است.</p>

<h3>انواع برنج‌های مرغوب شمال ایران</h3>
<ul>
  <li><strong>برنج طارم محلی و فریدونکنار:</strong> دارای عطر و طعم بسیار قوی و مناسب برای مهمانی‌های اصیل ایرانی.</li>
  <li><strong>برنج هاشمی:</strong> دانه‌های بلندتر، بافتی نرم‌تر و ماندگاری فوق‌العاده حتی پس از چند ساعت از پخت.</li>
  <li><strong>برنج دمسیاه و کاظمی:</strong> از باکیفیت‌ترین ارقام کم‌محصول با ری و قد کشیدن خیره‌کننده.</li>
</ul>

<h3>رازهای طلایی پخت چلو مجلسی دانه دانه</h3>
<ol>
  <li><strong>شستشوی ملایم:</strong> برنج را ۳ تا ۴ بار با آب ولرم بدون چنگ زدن بشویید تا گرد نشاسته اضافه خارج شود.</li>
  <li><strong>خیساندن اصولی:</strong> برنج کهنه حداقل ۲ تا ۳ ساعت در آب ولرم به همراه یک قاشق غذاخوری نمک دانه درشت خیس بخورد.</li>
  <li><strong>زمان آبکش کردن:</strong> زمانی که دانه برنج روی سطح آب شناور شد و مغز آن نه خام و نه له شده باشد، زمان طلایی آبکش است.</li>
  <li><strong>دم کشیدن با بخار ملایم:</strong> ایجاد سوراخ‌هایی روی برنج و اضافه کردن مخلوط روغن حیوانی یا کره به همراه زعفران دم‌کرده قائنات.</li>
</ol>

<blockquote>نکته کلیدی: برای تشخیص برنج کهنه و اعلا، یک دانه آن را زیر دندان خرد کنید؛ برنج مرغوب و خشک به سختی شکسته می‌شود و عطر آن بلافاصله حس می‌گردد.</blockquote>",
                    featuredImageUrl: "/uploads/articles/guide-rice.webp",
                    imageAlt: "برنج طارم معطر اصیل شمال ایران در دیس سنتی",
                    category: "خواربار و غلات",
                    tags: "برنج ایرانی, آشپزی سنتی, برنج طارم, برنج هاشمی, راهنمای خرید",
                    author: "مهندس آرش شریفی",
                    readingTimeMinutes: 5,
                    status: ArticleStatus.Published,
                    publishedAtUtc: DateTime.UtcNow.AddDays(-10),
                    metaTitle: "راهنمای جامع خرید و پخت برنج اصیل ایرانی | مجله تازه‌چین",
                    metaDescription: "بررسی تخصصی انواع برنج هاشمی و طارم محلی و آموزش گام‌به‌گام فوت‌وفن آبکش و کته برنج دانه دانه مجلسی.",
                    canonicalUrl: "/blog/guide-rice",
                    language: "fa"),

                Article.Create(
                    title: "خواص طلایی امگا ۳ و شیوه اصیل طبخ ماهی سالمون",
                    slug: "guide-salmon",
                    summary: "چرا مصرف مداوم ماهی سالمون و قزل‌آلای تازه برای سلامت قلب، عروق و تقویت حافظه توصیه می‌شود؟",
                    content: @"<h2>چرا امگا ۳ اسید چرب معجزه‌آسای قرن است؟</h2>
<p>اسیدهای چرب امگا ۳ شامل EPA و DHA از ضروری‌ترین چربی‌های مورد نیاز بدن هستند که ارگانیسم انسان توانایی ساخت آن‌ها را ندارد و باید حتماً از طریق رژیم غذایی تامین شوند. ماهی‌های آب‌های سرد نظیر سالمون و قزل‌آلا غنی‌ترین منبع شناخته‌شده این ترکیبات زیستی هستند.</p>

<h3>مهم‌ترین فواید اثبات‌شده ماهی سالمون برای سلامتی</h3>
<ul>
  <li><strong>محافظت از سیستم قلبی عروقی:</strong> کاهش سطح تری‌گلیسرید خون و تثبیت فشار خون شریانی.</li>
  <li><strong>بهبود کارکرد شناختی و حافظه:</strong> تقویت ساختار غشای سلول‌های عصبی مغز و پیشگیری از خستگی مفرط ذهنی.</li>
  <li><strong>سلامت پوست و مفاصل:</strong> کاهش چشمگیر التهابات بافتی و محافظت از کلاژن پوست در برابر پیری زودرس.</li>
</ul>

<h3>دستور پخت تابه ای سالمون با سس لیمو و شوید</h3>
<p>یکی از بزرگ‌ترین اشتباهات در طبخ سالمون، سرخ کردن طولانی‌مدت با حرارت بیش از حد است که چربی‌های مفید امگا ۳ را اکسید می‌کند. روش بهینه گریل یا پخت تابه ای ملایم است:</p>
<ol>
  <li>فیله ماهی را با دستمال حوله‌ای به طور کامل خشک نمایید.</li>
  <li>با مقداری روغن زیتون فرابکر، نمک دریایی، فلفل سیاه تازه و پودر سیر ماساژ دهید.</li>
  <li>در تابه نچسب داغ، ابتدا سمت پوست را به مدت ۴ دقیقه با حرارت متوسط برشته کنید تا ترد شود.</li>
  <li>سپس برگردانید و ۳ دقیقه دیگر بپزید. در پایان مقداری کره طبیعی، آب لیمو ترش تازه و شوید ساطوری اضافه کنید.</li>
</ol>",
                    featuredImageUrl: "/uploads/articles/guide-salmon.webp",
                    imageAlt: "فیله تازه ماهی سالمون نروژی همراه با رزماری و لیمو ترش",
                    category: "آبزیان و سلامت",
                    tags: "ماهی سالمون, امگا ۳, سلامت قلب, طبخ ماهی, رژیم غذایی سالم",
                    author: "دکتر سارا فرهادی",
                    readingTimeMinutes: 4,
                    status: ArticleStatus.Published,
                    publishedAtUtc: DateTime.UtcNow.AddDays(-8),
                    metaTitle: "خواص امگا ۳ و طرز پخت اصیل ماهی سالمون | مجله تازه‌چین",
                    metaDescription: "ارزش غذایی بی‌نظیر ماهی سالمون و آموزش روش گریل و پخت خانگی بدون بوی زهم با حفظ حداکثری اسیدهای چرب مفید.",
                    canonicalUrl: "/blog/guide-salmon",
                    language: "fa"),

                Article.Create(
                    title: "روش‌های ساده ماندگاری طولانی سبزیجات تازه در یخچال",
                    slug: "guide-vegetables",
                    summary: "تکنیک‌های ساده خانگی جهت حفظ رطوبت، ویتامین‌ها و تردی انواع کاهو، سبزیجات خوردن، خیار و هویج.",
                    content: @"<h2>چالش همیشگی پلاسیدگی سبزیجات در یخچال</h2>
<p>بسیاری از خانواده‌ها با مشکل پلاسیده شدن و لزج شدن سبزی خوردن و کاهو ظرف ۲ تا ۳ روز پس از خرید مواجه هستند. این پدیده به دلیل تعریق گیاه و تجمع رطوبت اضافه در پلاستیک‌های خرید رخ می‌دهد. با رعایت چند اصل علمی ساده می‌توانید ماندگاری آن‌ها را تا ۲ الی ۳ هفته افزایش دهید.</p>

<h3>تکنیک‌های ۳ مرحله‌ای برای سبزی خوردن و کاهو</h3>
<ol>
  <li><strong>شستشو و خشک کردن کامل (مهم‌ترین گام):</strong> پس از ضدعفونی و شستشو، از سبزی‌خشک‌کن دستی استفاده کنید تا هیچ قطره آب محسوسی روی برگ‌ها باقی نماند.</li>
  <li><strong>استفاده از حوله کاغذی رطوبت‌گیر:</strong> کف ظرف شیشه‌ای یا پلاستیکی درب‌دار را با ۲ لایه حوله کاغذی بپوشانید. سبزی‌ها را روی آن قرار داده و روی سطح آن‌ها نیز یک حوله کاغذی بگذارید.</li>
  <li><strong>جریان کنترل‌شده هوا:</strong> درب ظرف را نیمه‌باز یا دارای سوپاپ تهویه قرار دهید تا گاز اتیلن تجمع نیابد.</li>
</ol>

<h3>نگهداری هویج، کرفس و خیار</h3>
<p>برای حفظ تردی فوق‌العاده خیار و هویج، هرگز آن‌ها را کنار موز یا گوجه‌فرنگی قرار ندهید، زیرا اتیلن ساطع‌شده از گوجه فرآیند پیری خیار را تا ۳ برابر تسریع می‌کند. هویج‌ها را نیز بدون سر سبز در کشوی میوه نگهداری فرمایید.</p>",
                    featuredImageUrl: "/uploads/articles/guide-vegetables.webp",
                    imageAlt: "انواع سبزیجات تازه و کاهوی شسته‌شده در ظروف نگهداری یخچال",
                    category: "ترفندهای خانه",
                    tags: "نگهداری مواد غذایی, سبزیجات تازه, ترفندهای آشپزخانه, کاهش ضایعات غذا",
                    author: "نیلوفر کاظمی",
                    readingTimeMinutes: 3,
                    status: ArticleStatus.Published,
                    publishedAtUtc: DateTime.UtcNow.AddDays(-5),
                    metaTitle: "روش‌های ماندگاری طولانی سبزیجات در یخچال | مجله تازه‌چین",
                    metaDescription: "آموزش ترفندهای اصولی جلوگیری از پلاسیدگی و کپک‌زدگی سبزی خوردن، کاهو رسمی و کلم در یخچال خانگی.",
                    canonicalUrl: "/blog/guide-vegetables",
                    language: "fa"),

                Article.Create(
                    title: "صبحانه سنتی و مقوی ایرانی برای آغاز پرانرژی روز",
                    slug: "guide-breakfast",
                    summary: "ترکیب طلایی پنیر سنتی لیقوان، گردوی تویسرکان، عسل طبیعی سبلان و چای دبش با نان سنگک تنوری داغ.",
                    content: @"<h2>جایگاه صبحانه در سلامت جسم و روان</h2>
<p>صبحانه سنتی ایرانی یکی از غنی‌ترین و متوازن‌ترین الگوهای صبحگاهی در جهان است که تعادل دقیقی میان پروتئین‌های دیرجذب، کربوهیدرات‌های پیچیده و چربی‌های غیراشباع گیاهی برقرار می‌سازد. این ترکیب مانع از افت ناگهانی قند خون و احساس رخوت در میانه‌روز می‌شود.</p>

<h3>اجزای طلایی سفره صبحانه ایرانی</h3>
<ul>
  <li><strong>نان سنگک سبوس‌دار تنوری:</strong> سرشار از فیبر و ویتامین‌های گروه B که احساس سیری پایدار ایجاد می‌کند.</li>
  <li><strong>پنیر لیقوان اصیل آذربایجان:</strong> فرآوری‌شده از شیر گوسفندی در دمای خنک کوهستان با مقادیر سرشار از کلسیم، پروبیوتیک‌های فعال و پروتئین وی.</li>
  <li><strong>مغز گردوی تویسرکان:</strong> منبع گیاهی فوق‌العاده اسیدهای چرب امگا ۳ و آنتی‌اکسیدان‌های تقویت‌کننده سلول‌های مغزی.</li>
  <li><strong>عسل گون یا آویشن کوهی:</strong> قند طبیعی و آنزیم‌های فعال گوارشی با خاصیت ضدباکتریایی.</li>
</ul>

<h3>چای اصیل ایرانی؛ چاشنی صمیمیت سفره</h3>
<p>چای سیاه برداشت بهاره لاهیجان که به آرامی با دو عدد هل شکسته و اندکی گل سرخ دم کشیده باشد، آنتی‌اکسیدان‌های پلی‌فنولی بی‌نظیری را به همراه آرامش خاطر برای شروع یک روز کاری پرتحرک فراهم می‌سازد.</p>",
                    featuredImageUrl: "/uploads/articles/guide-breakfast.webp",
                    imageAlt: "سفره اصیل صبحانه ایرانی با نان سنگک، پنیر سنتی، گردو و چای زعفرانی",
                    category: "تغذیه سالم",
                    tags: "صبحانه ایرانی, پنیر لیقوان, عسل طبیعی, گردو, انرژی صبحگاهی",
                    author: "علیرضا مهرپویا",
                    readingTimeMinutes: 6,
                    status: ArticleStatus.Published,
                    publishedAtUtc: DateTime.UtcNow.AddDays(-2),
                    metaTitle: "صبحانه سنتی و مقوی ایرانی برای آغاز روز | مجله تازه‌چین",
                    metaDescription: "بررسی ارزش غذایی سفره صبحانه اصیل ایرانی با پنیر لیقوان، گردو، عسل کوهی و نان سنتی جهت افزایش تمرکز و نشاط روزانه.",
                    canonicalUrl: "/blog/guide-breakfast",
                    language: "fa")
            };

            foreach (var art in sampleArticles)
            {
                if (!await context.Articles.AnyAsync(a => a.Slug == art.Slug))
                {
                    art.SetProvenance(DataOrigin.DemoSeed, null, isProtected: false);
                    await context.Articles.AddAsync(art);
                }
            }

            await context.SaveChangesAsync();

            // 10. Seed Media Assets (کتابخانه رسانه متمرکز)
            if (!await context.MediaAssets.AnyAsync())
            {
                logger.LogInformation("Seeding Media Assets...");
                var mediaList = new List<MediaAsset>
                {
                    MediaAsset.Create("banner-hero-fresh.webp", "banner-hero-fresh.webp", "/uploads/banners/banner-hero-fresh.webp", "image/webp", 245000, 1920, 800, "طراوت و تازگی مواد غذایی", "بنر اصلی تازه‌چین", "banners"),
                    MediaAsset.Create("banner-hero-discount.webp", "banner-hero-discount.webp", "/uploads/banners/banner-hero-discount.webp", "image/webp", 218000, 1920, 800, "جشنواره پروتئین و لبنیات", "بنر تخفیف پروتئین", "banners"),
                    MediaAsset.Create("banner-mid-fruits.webp", "banner-mid-fruits.webp", "/uploads/banners/banner-mid-fruits.webp", "image/webp", 185000, 1200, 450, "میوه و سبزیجات دستچین", "بنر میوه و سبزیجات", "banners"),
                    MediaAsset.Create("banner-mid-pantry.webp", "banner-mid-pantry.webp", "/uploads/banners/banner-mid-pantry.webp", "image/webp", 192000, 1200, 450, "خواربار و مایحتاج روزانه", "بنر خواربار و برنج", "banners"),
                    MediaAsset.Create("guide-rice.webp", "guide-rice.webp", "/uploads/articles/guide-rice.webp", "image/webp", 140000, 800, 600, "برنج طارم معطر اصیل شمال ایران", "تصویر برنج مجلسی ایرانی", "articles"),
                    MediaAsset.Create("guide-salmon.webp", "guide-salmon.webp", "/uploads/articles/guide-salmon.webp", "image/webp", 152000, 800, 600, "فیله تازه ماهی سالمون نروژی", "تصویر پخت سالمون", "articles"),
                    MediaAsset.Create("guide-vegetables.webp", "guide-vegetables.webp", "/uploads/articles/guide-vegetables.webp", "image/webp", 138000, 800, 600, "انواع سبزیجات تازه و کاهو", "تصویر نگهداری سبزیجات", "articles"),
                    MediaAsset.Create("guide-breakfast.webp", "guide-breakfast.webp", "/uploads/articles/guide-breakfast.webp", "image/webp", 165000, 800, 600, "سفره اصیل صبحانه ایرانی با نان سنگک", "تصویر صبحانه سنتی ایرانی", "articles"),
                    MediaAsset.Create("fresh-fruits.webp", "fresh-fruits.webp", "/uploads/categories/fresh-fruits.webp", "image/webp", 95000, 400, 400, "میوه‌های دستچین روز", "دسته میوه تازه", "categories"),
                    MediaAsset.Create("dairy-and-eggs.webp", "dairy-and-eggs.webp", "/uploads/categories/dairy-and-eggs.webp", "image/webp", 89000, 400, 400, "لبنیات و فرآورده‌های شیری", "دسته لبنیات", "categories"),
                    MediaAsset.Create("meat-and-poultry.webp", "meat-and-poultry.webp", "/uploads/categories/meat-and-poultry.webp", "image/webp", 102000, 400, 400, "گوشت گرم و پروتئین", "دسته گوشت و مرغ", "categories"),
                    MediaAsset.Create("rice-and-grains.webp", "rice-and-grains.webp", "/uploads/categories/rice-and-grains.webp", "image/webp", 91000, 400, 400, "برنج اصیل شمال و غلات", "دسته برنج و غلات", "categories")
                };

                foreach (var media in mediaList)
                {
                    media.SetProvenance(DataOrigin.DemoSeed, null, isProtected: false);
                    await context.MediaAssets.AddAsync(media);
                }

                await context.SaveChangesAsync();
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "An error occurred while seeding CMS and SEO data.");
        }
    }
}

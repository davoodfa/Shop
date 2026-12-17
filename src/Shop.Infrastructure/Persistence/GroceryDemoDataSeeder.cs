using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Shop.Domain.Common;
using Shop.Domain.Modules.Bootstrap;
using Shop.Domain.Modules.Catalog;
using Shop.Domain.Modules.Cms;
using Shop.Domain.Modules.Inventory;
using Shop.Domain.Modules.Pricing;
using Shop.Domain.Modules.Promotions;
using Shop.Domain.Modules.Shipping;

namespace Shop.Infrastructure.Persistence;

public static class GroceryDemoDataSeeder
{
    public const string CurrentDemoVersion = "1.0.0";

    public static async Task SeedAsync(IServiceProvider serviceProvider, bool forceSeed = false)
    {
        using var scope = serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ShopDbContext>();
        var webHost = scope.ServiceProvider.GetService<IWebHostEnvironment>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("GroceryDemoDataSeeder");

        try
        {
            var bootstrapState = await context.StoreBootstrapStates.OrderByDescending(s => s.CreatedAtUtc).FirstOrDefaultAsync();

            // Provenance & Lifecycle check:
            if (!forceSeed && bootstrapState is not null)
            {
                if (bootstrapState.Status == BootstrapStatus.DemoPurged || bootstrapState.Status == BootstrapStatus.CustomStore)
                {
                    logger.LogInformation("Store bootstrap status is '{Status}'. Skipping demo data seeding per provenance rules.", bootstrapState.Status);
                    return;
                }

                if (bootstrapState.Status == BootstrapStatus.DemoSeeded)
                {
                    logger.LogInformation("Store is already initialized with DemoSeed batch {BatchId}. Skipping.", bootstrapState.ActiveSeedBatchId);
                    return;
                }
            }

            // Adopt pre-existing un-provenanced demo data if present
            var hasFruits = await context.Categories.AnyAsync(c => c.Slug == "fresh-fruits");
            if (!forceSeed && hasFruits && bootstrapState is null)
            {
                logger.LogInformation("Adopting existing demo data into bootstrap state and seed batch...");
                var initialBatch = SeedBatch.Create(CurrentDemoVersion, "GroceryDemo-Initial", 102);
                context.SeedBatches.Add(initialBatch);

                var existingCategories = await context.Categories.ToListAsync();
                foreach (var c in existingCategories) c.SetProvenance(DataOrigin.DemoSeed, initialBatch.Id);

                var existingBrands = await context.Brands.ToListAsync();
                foreach (var b in existingBrands) b.SetProvenance(DataOrigin.DemoSeed, initialBatch.Id);

                var existingProducts = await context.Products.Include(p => p.Variants).Include(p => p.Images).ToListAsync();
                foreach (var p in existingProducts)
                {
                    p.SetProvenance(DataOrigin.DemoSeed, initialBatch.Id);
                    foreach (var v in p.Variants) v.SetProvenance(DataOrigin.DemoSeed, initialBatch.Id);
                    foreach (var img in p.Images) img.SetProvenance(DataOrigin.DemoSeed, initialBatch.Id);
                }

                var existingShipping = await context.ShippingMethods.ToListAsync();
                foreach (var sm in existingShipping) sm.SetProvenance(DataOrigin.DemoSeed, initialBatch.Id);

                var existingCoupons = await context.Coupons.ToListAsync();
                foreach (var cp in existingCoupons) cp.SetProvenance(DataOrigin.DemoSeed, initialBatch.Id);

                var prevBanners = await context.Banners.ToListAsync();
                foreach (var bn in prevBanners) bn.SetProvenance(DataOrigin.DemoSeed, initialBatch.Id);

                var newState = StoreBootstrapState.Initialize();
                newState.MarkDemoSeeded(initialBatch.Id, CurrentDemoVersion);
                context.StoreBootstrapStates.Add(newState);

                await context.SaveChangesAsync();
                logger.LogInformation("Successfully adopted existing demo data into SeedBatch {BatchId}.", initialBatch.Id);
                return;
            }

            if (!forceSeed && hasFruits)
            {
                logger.LogInformation("Grocery demo data already present. Skipping.");
                return;
            }

            logger.LogInformation("Starting Grocery Demo Data Seeder for «فروشگاه تازهچین» (Seed Version: {Version})...", CurrentDemoVersion);

            var rootDir = ResolveSolutionRoot();
            var webRootDir = webHost?.WebRootPath ?? Path.Combine(rootDir, "src", "Shop.Api", "wwwroot");
            Directory.CreateDirectory(webRootDir);

            // Create active SeedBatch
            var seedBatch = SeedBatch.Create(CurrentDemoVersion, "GroceryDemo-Standard", 102);
            context.SeedBatches.Add(seedBatch);

            // 1. Ensure Categories, Brands, and Banners SVG assets exist
            GroceryDemoAssetGenerator.EnsureSeedAssets(rootDir, webRootDir);

            // 2. Seed 13 Categories
            var categories = new List<Category>
            {
                Category.Create("میوه تازه", "fresh-fruits", "انواع میوه‌های دستچین، تازه و فصلی با بهترین کیفیت", "/uploads/categories/fresh-fruits.webp", null, 1),
                Category.Create("سبزیجات تازه", "fresh-vegetables", "انواع سبزیجات بوته‌ای، برگی و ریشه‌ای تازه", "/uploads/categories/fresh-vegetables.webp", null, 2),
                Category.Create("لبنیات و تخم‌مرغ", "dairy-and-eggs", "شیر، ماست، پنیر، کره، خامه، دوغ و تخم‌مرغ تازه روز", "/uploads/categories/dairy-and-eggs.webp", null, 3),
                Category.Create("گوشت و مرغ", "meat-and-poultry", "گوشت گوسفندی، گوساله و مرغ کشتار روز پاک‌شده و بهداشتی", "/uploads/categories/meat-and-poultry.webp", null, 4),
                Category.Create("ماهی و آبزیان", "fish-and-seafood", "ماهی تازه قزل‌آلا، سالمون، میگو و آبزیان دریایی خلیج فارس و خزر", "/uploads/categories/fish-and-seafood.webp", null, 5),
                Category.Create("نان و شیرینی", "bread-and-bakery", "انواع نان‌های سنتی، باگت فرانسوی، تست و شیرینی‌های تازه", "/uploads/categories/bread-and-bakery.webp", null, 6),
                Category.Create("برنج و غلات", "rice-and-grains", "برنج اصیل طارم و دمسیاه شمال، جو پرک و غلات مقوی", "/uploads/categories/rice-and-grains.webp", null, 7),
                Category.Create("حبوبات و خشکبار", "legumes-and-nuts", "عدس، لوبیا، نخود پاک‌شده، پسته، گردو و مغزیجات اعلا", "/uploads/categories/legumes-and-nuts.webp", null, 8),
                Category.Create("ماکارونی و کنسرو", "pasta-and-canned", "انواع اسپاگتی، پاستا، رب گوجه‌فرنگی و کنسروهای غذایی", "/uploads/categories/pasta-and-canned.webp", null, 9),
                Category.Create("نوشیدنی‌ها", "beverages", "آبمیوه طبیعی، چای اعلا، نوشابه، ماءالشعیر و آب معدنی", "/uploads/categories/beverages.webp", null, 10),
                Category.Create("تنقلات و شکلات", "snacks-and-sweets", "انواع شکلات، بیسکویت، چیپس، پفک و ویفر مرغوب", "/uploads/categories/snacks-and-sweets.webp", null, 11),
                Category.Create("مواد غذایی منجمد", "frozen-foods", "سیب‌زمینی نیمه‌آماده، فلافل، بستنی و سبزیجات منجمد", "/uploads/categories/frozen-foods.webp", null, 12),
                Category.Create("شوینده و بهداشت", "detergents-and-hygiene", "مایع ظرفشویی، ژل لباسشویی، دستمال کاغذی و صابون", "/uploads/categories/detergents-and-hygiene.webp", null, 13)
            };

            foreach (var cat in categories)
            {
                cat.SetProvenance(DataOrigin.DemoSeed, seedBatch.Id);
            }

            context.Categories.AddRange(categories);
            await context.SaveChangesAsync();
            var catMap = categories.ToDictionary(c => c.Slug, c => c.Id);

            // 3. Seed 10 Persian Brands
            var brands = new List<Brand>
            {
                Brand.Create("کاله", "kalleh", "پیشگام در فرآورده‌های لبنی با کیفیت جهانی", "/uploads/brands/kalleh.svg"),
                Brand.Create("میهن", "mihan", "تولیدکننده فرآورده‌های لبنی و بستنی با نشان استاندارد", "/uploads/brands/mihan.svg"),
                Brand.Create("پگاه", "pegah", "صنایع شیر ایران با نیم قرن سابقه درخشان سلامت", "/uploads/brands/pegah.svg"),
                Brand.Create("زر ماکارون", "zar-macaron", "برترین تولیدکننده پاستا، اسپاگتی و رشته‌های غذایی", "/uploads/brands/zar-macaron.svg"),
                Brand.Create("طبیعت", "tabiat", "برنج ممتاز ایرانی، روغن سرخ‌کردنی و رب گوجه‌فرنگی خالص", "/uploads/brands/tabiat.svg"),
                Brand.Create("گلستان", "golestan", "نامی اصیل در چای، برنج، زعفران و حبوبات مرغوب", "/uploads/brands/golestan.svg"),
                Brand.Create("چوپان", "choopan", "محصولات لبنی سنتی و سالم بدون هیچ ماده نگهدارنده", "/uploads/brands/choopan.svg"),
                Brand.Create("سن‌ایچ", "sunich", "آبمیوه‌های پالپ‌دار و طبیعی با طعم‌های اصیل میوه", "/uploads/brands/sunich.svg"),
                Brand.Create("پرسیل", "persil", "بالاترین قدرت لکه‌بری و درخشندگی در شوینده‌های البسه", "/uploads/brands/persil.svg"),
                Brand.Create("سافتلن", "softlan", "لطافت‌بخش و پاک‌کننده حوله، البسه و ظروف خانگی", "/uploads/brands/softlan.svg")
            };

            foreach (var br in brands)
            {
                br.SetProvenance(DataOrigin.DemoSeed, seedBatch.Id);
            }

            context.Brands.AddRange(brands);
            await context.SaveChangesAsync();
            var brandMap = brands.ToDictionary(b => b.Slug, b => b.Id);

            // 4. Products Definitions: 102 items
            var pDefs = GetProductDefinitions();
            var products = new List<Product>();

            foreach (var p in pDefs)
            {
                var brandId = !string.IsNullOrEmpty(p.BrandSlug) && brandMap.ContainsKey(p.BrandSlug) ? brandMap[p.BrandSlug] : (Guid?)null;
                var product = Product.Create(
                    name: p.Name,
                    slug: p.Slug,
                    basePrice: p.Price,
                    shortDescription: p.ShortDesc,
                    fullDescription: p.FullDesc,
                    brandId: brandId,
                    isFeatured: p.IsFeatured,
                    metaTitle: $"{p.Name} | خرید آنلاین سوپرمارکت تازهچین",
                    metaDescription: $"خرید اینترنتی {p.Name} با بهترین قیمت، تحویل فوری زیر ۲ ساعت و تضمین اصالت و تازگی در تازهچین.");

                product.Publish();
                product.SetProvenance(DataOrigin.DemoSeed, seedBatch.Id);

                if (catMap.TryGetValue(p.CatSlug, out var catId))
                {
                    product.AddCategory(catId, isPrimary: true);
                }

                // Add primary purchasable variant
                product.AddVariant(
                    sku: p.Sku,
                    price: p.Price,
                    compareAtPrice: p.ComparePrice,
                    costPrice: Math.Round(p.Price * 0.75m, 2),
                    weightKg: p.WeightKg);

                foreach (var v in product.Variants)
                {
                    v.SetProvenance(DataOrigin.DemoSeed, seedBatch.Id);
                }

                // Add local WebP image
                var imgUrl = $"/uploads/products/{p.Slug}.webp";
                product.AddImage(imgUrl, p.Name, isMain: true, displayOrder: 0);

                foreach (var img in product.Images)
                {
                    img.SetProvenance(DataOrigin.DemoSeed, seedBatch.Id);
                }

                // Add product specifications
                product.AddSpecification("مشخصات کلی", "واحد سنجش", p.Unit, 1);
                product.AddSpecification("مشخصات کلی", "کشور سازنده", "ایران", 2);
                if (!string.IsNullOrEmpty(p.BrandName))
                {
                    product.AddSpecification("مشخصات کلی", "برند", p.BrandName, 3);
                }
                product.AddSpecification("شرایط نگهداری", "دمای مطلوب نگهداری", p.StorageCondition, 4);

                // Ensure local asset exists
                GroceryDemoAssetGenerator.EnsureProductAsset(
                    rootDir,
                    webRootDir,
                    p.Slug,
                    p.Name,
                    p.Icon,
                    p.Unit,
                    p.BrandName ?? "تازه‌چین",
                    p.Color1,
                    p.Color2);

                products.Add(product);
            }

            context.Products.AddRange(products);
            await context.SaveChangesAsync();
            logger.LogInformation("Successfully inserted {Count} grocery products.", products.Count);

            // 5. Seed Central Warehouse & Initial Stock
            var centralWarehouse = await context.Warehouses.FirstOrDefaultAsync(w => w.Code == "WH-CENTRAL-01" || (w.IsDefault && w.IsActive));
            if (centralWarehouse is null)
            {
                centralWarehouse = Warehouse.Create("WH-CENTRAL-01", "انبار مرکزی سوپرمارکت تازهچین", "تهران، میدان آزادی، بلوار شهید لشگری، مجتمع ترابری تازهچین", isDefault: true);
                centralWarehouse.SetProvenance(DataOrigin.DemoSeed, seedBatch.Id);
                context.Warehouses.Add(centralWarehouse);
                await context.SaveChangesAsync();
            }

            var stockItems = new List<StockItem>();
            foreach (var prod in products)
            {
                var primaryVariant = prod.Variants.First();
                var stockItem = StockItem.Create(
                    productVariantId: primaryVariant.Id,
                    warehouseId: centralWarehouse.Id,
                    sku: primaryVariant.Sku,
                    initialQuantityOnHand: 150,
                    reorderPoint: 15);

                stockItems.Add(stockItem);
            }

            context.StockItems.AddRange(stockItems);
            await context.SaveChangesAsync();
            logger.LogInformation("Successfully seeded initial stock (150 units each) for {Count} variants.", stockItems.Count);

            // 6. Seed Demo Shipping Methods
            var existingMethods = await context.ShippingMethods.ToListAsync();
            if (!existingMethods.Any(sm => sm.Name.Contains("پیک اکسپرس تازهچین")))
            {
                var expressShipping = ShippingMethod.Create(
                    name: "پیک اکسپرس تازهچین (تحویل زیر ۲ ساعت در تهران)",
                    cost: 35000,
                    description: "ارسال سریع سوپرمارکتی با حفظ زنجیره سرمایش و تحویل درب واحد",
                    estimatedDays: 1,
                    freeAboveSubtotal: 400000);
                expressShipping.SetProvenance(DataOrigin.DemoSeed, seedBatch.Id);

                var standardShipping = ShippingMethod.Create(
                    name: "ارسال عادی سوپرمارکتی (بازه انتخابی مشتری)",
                    cost: 25000,
                    description: "ارسال در بازه‌های زمانی منتخب صبح و عصر با ناوگان تازه‌چین",
                    estimatedDays: 1,
                    freeAboveSubtotal: 300000);
                standardShipping.SetProvenance(DataOrigin.DemoSeed, seedBatch.Id);

                context.ShippingMethods.AddRange(expressShipping, standardShipping);
                await context.SaveChangesAsync();
                logger.LogInformation("Seeded demo grocery shipping methods.");
            }

            // 7. Seed Opening Coupon
            if (!await context.Coupons.AnyAsync(c => c.Code == "TAZEH20"))
            {
                var coupon = Coupon.Create(
                    code: "TAZEH20",
                    discountType: DiscountType.Percentage,
                    discountValue: 20,
                    description: "کد تخفیف ۲۰٪ افتتاحیه سوپرمارکت تازهچین برای سفارش‌های بالای ۲۰۰ هزار تومان",
                    minOrderAmount: 200000,
                    maxDiscountAmount: 100000,
                    usageLimit: 5000,
                    perCustomerUsageLimit: 1,
                    startDateUtc: DateTime.UtcNow.AddDays(-1),
                    endDateUtc: DateTime.UtcNow.AddMonths(6));
                coupon.SetProvenance(DataOrigin.DemoSeed, seedBatch.Id);

                context.Coupons.Add(coupon);
                await context.SaveChangesAsync();
                logger.LogInformation("Seeded demo coupon 'TAZEH20'.");
            }

            // 8. Seed Grocery Banners
            var existingBanners = await context.Banners.ToListAsync();
            if (!existingBanners.Any(b => b.LinkUrl == "/products" && b.Slot == "HomeHero"))
            {
                var b1 = Banner.Create(
                    "طراوت و تازگی مواد غذایی، هر روز در خانه شما",
                    "ارسال اکسپرس زیر ۲ ساعت در تهران با تازه‌چین",
                    "/uploads/banners/banner-hero-fresh.webp",
                    "/products",
                    "HomeHero",
                    1);
                b1.SetProvenance(DataOrigin.DemoSeed, seedBatch.Id);

                var b2 = Banner.Create(
                    "جشنواره تخفیف‌های پروتئین و لبنیات",
                    "تا ۳۰٪ تخفیف روی منتخب محصولات کاله، میهن و پگاه",
                    "/uploads/banners/banner-hero-discount.webp",
                    "/c/dairy-and-eggs",
                    "HomeHero",
                    2);
                b2.SetProvenance(DataOrigin.DemoSeed, seedBatch.Id);

                var b3 = Banner.Create(
                    "میوه و سبزیجات تازه دستچین روز",
                    "ضمانت ۱۰۰٪ سلامت، تازگی و بازگشت بی‌قیدوشرط کالا",
                    "/uploads/banners/banner-mid-fruits.webp",
                    "/c/fresh-fruits",
                    "HomeMid",
                    1);
                b3.SetProvenance(DataOrigin.DemoSeed, seedBatch.Id);

                var b4 = Banner.Create(
                    "خرید آسان خواربار و مایحتاج روزانه خانه",
                    "بهترین قیمت برنج طارم، روغن، پاستا و شوینده‌ها",
                    "/uploads/banners/banner-mid-pantry.webp",
                    "/c/rice-and-grains",
                    "HomeMid",
                    2);
                b4.SetProvenance(DataOrigin.DemoSeed, seedBatch.Id);

                context.Banners.AddRange(b1, b2, b3, b4);
                await context.SaveChangesAsync();
                logger.LogInformation("Seeded fresh grocery home banners.");
            }

            // Record bootstrap state
            if (bootstrapState is null)
            {
                bootstrapState = StoreBootstrapState.Initialize();
                context.StoreBootstrapStates.Add(bootstrapState);
            }
            bootstrapState.MarkDemoSeeded(seedBatch.Id, CurrentDemoVersion);
            await context.SaveChangesAsync();

            logger.LogInformation("Grocery Demo Data Seeder successfully completed with batch {BatchId}.", seedBatch.Id);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "An error occurred during grocery demo data seeding.");
            throw;
        }
    }

    private record ProductSeedDef(
        string Name,
        string Slug,
        string Sku,
        string CatSlug,
        string? BrandSlug,
        string? BrandName,
        decimal Price,
        decimal? ComparePrice,
        string Unit,
        double WeightKg,
        string StorageCondition,
        string ShortDesc,
        string FullDesc,
        string Icon,
        string Color1,
        string Color2,
        bool IsFeatured = false);

    private static List<ProductSeedDef> GetProductDefinitions()
    {
        return new List<ProductSeedDef>
        {
            // Category 1: fresh-fruits (8)
            new("سیب سرخ دماوند", "red-apple-damavand", "SKU-FRU-001", "fresh-fruits", null, "تازه‌چین", 29000, 35000, "کیلوگرم", 1.0, "دمای یخچال (۲ تا ۶ درجه)", "سیب سرخ صادراتی دستچین دماوند با طعم شیرین و آبدار", "سیب سرخ مرغوب منطقه دماوند دستچین شده و ضدعفونی شده با بافت ترد و شیرین مناسب مصرف روزانه و پذیرایی.", "🍎", "#fee2e2", "#fca5a5", true),
            new("موز وارداتی ممتاز", "premium-banana", "SKU-FRU-002", "fresh-fruits", null, "تازه‌چین", 85000, null, "کیلوگرم", 1.0, "دمای محیط خنک (۱۴ تا ۱۸ درجه)", "موز اکوادوری خوشه درشت با پوسته بدون لک و طعم عالی", "موز وارداتی درجه یک سرشار از پتاسیم و انرژی مناسب برای وعده صبحانه و ورزشکاران.", "🍌", "#fef9c3", "#fde047", true),
            new("پرتقال تامسون شمال", "thomson-orange", "SKU-FRU-003", "fresh-fruits", null, "تازه‌چین", 24000, 28000, "کیلوگرم", 1.0, "دمای خنک و یخچال", "پرتقال تامسون آبدار و شیرین باغات مازندران", "پرتقال تامسون شمال با پالپ گوشتی و پرآب، سرشار از ویتامین C جهت تقویت سیستم ایمنی.", "🍊", "#ffedd5", "#fb923c", true),
            new("نارنگی کلمنتین محلی", "clementine-tangerine", "SKU-FRU-004", "fresh-fruits", null, "تازه‌چین", 32000, null, "کیلوگرم", 1.0, "دمای یخچال", "نارنگی شیرین و پوست‌نازک بدون هسته", "نارنگی کلمنتین خوش‌خوراک و تازه، دستچین روز مناسب میان‌وعده کودکان و پذیرایی.", "🍊", "#ffedd5", "#f97316"),
            new("لیمو شیرین جهرم", "sweet-lemon-jahrom", "SKU-FRU-005", "fresh-fruits", null, "تازه‌چین", 28000, null, "کیلوگرم", 1.0, "یخچال یا محیط خنک", "لیمو شیرین پرآب و دستچین باغات جهرم", "لیمو شیرین تازه با خاصیت ضدسرماخوردگی و تب‌بر طبیعی، بسیار آبدار و گوارا.", "🍋", "#fef9c3", "#eab308"),
            new("کیوی هایوارد ممتاز", "kiwi-hayward", "SKU-FRU-006", "fresh-fruits", null, "تازه‌چین", 45000, 52000, "کیلوگرم", 1.0, "دمای یخچال", "کیوی هایوارد صادراتی تالش با گوشت سبز و ترد", "کیوی درشت و مرغوب تالش با ماندگاری بالا و غنی از آنتی‌اکسیدان.", "🥝", "#ecfdf5", "#86efac"),
            new("انار یاقوتی ساوه", "pomegranate-saveh", "SKU-FRU-007", "fresh-fruits", null, "تازه‌چین", 38000, null, "کیلوگرم", 1.0, "دمای خنک", "انار دانه درشت و قرمز ساوه با طعم ملس", "انار ساوه پوست‌نازک با دانه‌های یاقوتی پرآب و تاج سالم، مناسب آب‌انار و مصرف روزانه.", "🫐", "#ffe4e6", "#f43f5e", true),
            new("هندوانه تازه میناب", "watermelon-minab", "SKU-FRU-008", "fresh-fruits", null, "تازه‌چین", 35000, null, "عدد", 5.0, "محیط خنک", "هندوانه شیرین و قرمز با پوست نازک و بدون ریشه", "هندوانه دستچین شده تازه میناب تضمینی قرمز و آبدار با میانگین وزن ۵ تا ۶ کیلوگرم.", "🍉", "#fee2e2", "#ef4444"),

            // Category 2: fresh-vegetables (8)
            new("خیار گلخانه‌ای رسمی", "greenhouse-cucumber", "SKU-VEG-001", "fresh-vegetables", null, "تازه‌چین", 22000, 26000, "کیلوگرم", 1.0, "دمای یخچال", "خیار قلمی، معطر و بدون تلخی با طراوت کامل", "خیار گلخانه‌ای یکدست و قلمی مناسب برای سالاد شیرازی و پذیرایی مجلسی.", "🥒", "#dcfce7", "#4ade80", true),
            new("گوجه‌فرنگی بوته‌ای تازه", "fresh-tomato", "SKU-VEG-002", "fresh-vegetables", null, "تازه‌چین", 25000, null, "کیلوگرم", 1.0, "دمای محیط خنک", "گوجه‌فرنگی گوشتی، سفت و سرخ مناسب سالاد و طبخ", "گوجه‌فرنگی مرغوب بوته‌ای با عطر بومی و گوشت‌دار، بدون لک و پلاسیدگی.", "🍅", "#fee2e2", "#ef4444", true),
            new("سیب‌زمینی پشندی پاک‌شده", "cleaned-potato", "SKU-VEG-003", "fresh-vegetables", null, "تازه‌چین", 18000, null, "کیلوگرم", 1.0, "جای تاریک و خنک", "سیب‌زمینی سالم و بدون جوانه اردبیل", "سیب‌زمینی پشندی درجه یک با نشاسته مناسب برای سرخ کردن، پوره و طبخ انواع خوراک.", "🥔", "#fef3c7", "#f59e0b"),
            new("پیاز زرد مرغوب", "yellow-onion", "SKU-VEG-004", "fresh-vegetables", null, "تازه‌چین", 21000, null, "کیلوگرم", 1.0, "محیط خشک و خنک", "پیاز زرد مجلسی با پوسته خشک و بافت فشرده", "پیاز زرد درجه یک مناسب برای سرخ‌کردن، لعاب‌دهی به خورش و طعم‌سازی انواع غذا.", "🧅", "#ffedd5", "#d97706"),
            new("پیاز سرخ سالادی", "red-onion", "SKU-VEG-005", "fresh-vegetables", null, "تازه‌چین", 24000, null, "کیلوگرم", 1.0, "محیط خشک و خنک", "پیاز سرخ تند و تیز مناسب سالاد و کبابی", "پیاز سرخ دستچین با رنگ جذاب و طعم عالی مناسب مصرف خام، ترشی و انواع ساندویچ.", "🧅", "#ffe4e6", "#be123c"),
            new("کاهو پیچ رسمی تازه", "iceberg-lettuce", "SKU-VEG-006", "fresh-vegetables", null, "تازه‌چین", 16000, null, "عدد", 0.8, "یخچال", "کاهو سالادی پیچ با برگ‌های فشرده و ترد", "کاهو رسمی شاداب و تازه بدون برگ‌های زرد یا آفت‌زده مناسب انواع سالاد.", "🥬", "#dcfce7", "#22c55e"),
            new("هویج فرنگی شسته‌شده", "washed-carrot", "SKU-VEG-007", "fresh-vegetables", null, "تازه‌چین", 14000, null, "کیلوگرم", 1.0, "یخچال", "هویج فرنگی تازه و ترد پاک‌شده مناسب آب‌هویج و پخت", "هویج تازه بدون خاک و ترک‌خوردگی با قند طبیعی و غنی از بتاکاروتن.", "🥕", "#ffedd5", "#ea580c"),
            new("قارچ دکمه‌ای بسته ۴۰۰ گرمی", "button-mushroom-pack", "SKU-VEG-008", "fresh-vegetables", null, "تازه‌چین", 34000, 39000, "بسته", 0.4, "یخچال (۲ تا ۴ درجه)", "قارچ دکمه‌ای سفید و دربسته با بسته‌بندی بهداشتی", "قارچ مرغوب بدون لک و سیاهیدگی با بافت گوشتی و تازه مناسب برای سوپ، پیتزا و گریل.", "🍄", "#f1f5f9", "#cbd5e1", true),

            // Category 3: dairy-and-eggs (10)
            new("شیر کم‌چرب ۱.۵٪ کاله ۱ لیتر", "kalleh-lowfat-milk-1l", "SKU-DAI-001", "dairy-and-eggs", "kalleh", "کاله", 32000, 35000, "لیتر", 1.0, "یخچال", "شیر پاستوریزه کم‌چرب با غنی‌سازی کلسیم و ویتامین D", "شیر کم‌چرب کاله تهیه‌شده از شیر تازه گاو بدون مواد نگهدارنده مناسب رژیم سالم و مصرف روزانه خانواده.", "🥛", "#dbeafe", "#3b82f6", true),
            new("شیر پرچرب ۳٪ کاله ۱ لیتر", "kalleh-whole-milk-1l", "SKU-DAI-002", "dairy-and-eggs", "kalleh", "کاله", 35000, null, "لیتر", 1.0, "یخچال", "شیر کامل پرچرب کاله با طعم غنی و خامه طبیعی", "شیر پرچرب پاستوریزه و هموژنیزه کاله با کیفیت استاندارد و انرژی‌بخش.", "🥛", "#dbeafe", "#2563eb"),
            new("ماست همزده سون کاله ۹۰۰ گرم", "kalleh-seven-yogurt-900g", "SKU-DAI-003", "dairy-and-eggs", "kalleh", "کاله", 58000, 64000, "بسته", 0.9, "یخچال", "ماست همزده غلیظ و خامه‌ای با طعم ملایم", "ماست پرطرفدار سون کاله با بافت کرمی یکدست، بدون آب‌انداختگی، مکمل خوشمزه تمام وعده‌های غذایی.", "🥣", "#e0e7ff", "#6366f1", true),
            new("ماست یونانی پرپروتئین چوپان ۹۰۰ گرم", "choopan-greek-yogurt-900g", "SKU-DAI-004", "dairy-and-eggs", "choopan", "چوپان", 65000, null, "بسته", 0.9, "یخچال", "ماست سنتی چکیده یونانی غنی از پروتئین طبیعی", "ماست یونانی چوپان با غلظت عالی و بدون چربی ترانس، انتخابی ایده‌آل برای ورزشکاران و رژیم‌های سلامت‌محور.", "🥣", "#ecfdf5", "#059669"),
            new("پنیر سفید ایرانی پگاه ۴۰۰ گرم", "pegah-white-cheese-400g", "SKU-DAI-005", "dairy-and-eggs", "pegah", "پگاه", 42000, 47000, "بسته", 0.4, "یخچال", "پنیر پاستوریزه سفید UF پگاه با طعم اصیل صبحانه ایرانی", "پنیر سفید پگاه فرآوری‌شده به روش اولترافیلتراسیون با بافت نرم و برش‌پذیر همراه نان تازه و گردو.", "🧀", "#dbeafe", "#0284c7", true),
            new("کره پاستوریزه حیوانی میهن ۱۰۰ گرم", "mihan-butter-100g", "SKU-DAI-006", "dairy-and-eggs", "mihan", "میهن", 28000, null, "بسته", 0.1, "یخچال", "کره حیوانی با ۸۲٪ چربی شیر و عطر مطبوع", "کره صبحانه میهن با رنگ طلایی طبیعی، عطر ناب خامه، مناسب صبحانه، پخت برنج و شیرینی‌پزی.", "🧈", "#fef3c7", "#f59e0b"),
            new("خامه صبحانه صورتی کاله ۲۰۰ میلی‌لیتر", "kalleh-cream-200ml", "SKU-DAI-007", "dairy-and-eggs", "kalleh", "کاله", 22000, null, "بسته", 0.2, "یخچال", "خامه استریل پاکتی صبحانه با ۳۰٪ چربی", "خامه صبحانه محبوب کاله با بافت لطیف و غلظت استاندارد همراه عسل و مربا.", "🥛", "#fce7f3", "#ec4899"),
            new("دوغ محلی نعناع کاله ۱.۵ لیتر", "kalleh-mint-doogh-1-5l", "SKU-DAI-008", "dairy-and-eggs", "kalleh", "کاله", 32000, null, "لیتر", 1.5, "یخچال", "دوغ بدون گاز معطر به پودر نعناع تازه کوهی", "دوغ بطری کاله خنک و گوارا با سبزیجات معطر معتدل و هضم‌کننده طبیعی غذا.", "🍶", "#cffafe", "#06b6d4"),
            new("پنیر سنتی لیقوان تبریز ۵۰۰ گرم", "traditional-tabriz-cheese", "SKU-DAI-009", "dairy-and-eggs", null, "تازه‌چین", 110000, 125000, "بسته", 0.5, "یخچال", "پنیر اصیل گوسفندی لیقوان با ماندگاری در آب‌نمک", "پنیر لیقوان تبریز درجه یک پرچرب و دارای حفره‌های طبیعی با طعم نوستالژیک صبحانه سنتی.", "🧀", "#fef9c3", "#ca8a04"),
            new("تخم‌مرغ تازه‌چین شسته‌شده بسته ۲۰ عددی", "fresh-eggs-pack-20", "SKU-DAI-010", "dairy-and-eggs", null, "تازه‌چین", 110000, null, "بسته", 1.3, "یخچال", "تخم‌مرغ روز درشت، سورت‌شده و ضدعفونی بهداشتی", "تخم‌مرغ زرده طلایی تازه با پوسته سالم در بسته‌بندی مقاوم مناسب نیمرو، کیک و مصارف روزمره آشپزی.", "🥚", "#ffedd5", "#f97316", true),

            // Category 4: meat-and-poultry (8)
            new("ران مرغ کشتار روز تازه پاک‌شده", "fresh-chicken-thigh-1kg", "SKU-MEA-001", "meat-and-poultry", null, "تازه‌چین", 95000, null, "کیلوگرم", 1.0, "دمای ۰ تا ۴ درجه یخچال", "ران مرغ با پوست شسته‌شده با کنترل دامپزشکی", "ران مرغ تازه و بدون بو با ماندگاری بالا، مناسب برای زرشک‌پلو با مرغ و کباب تابه.", "🍗", "#ffe4e6", "#f43f5e", true),
            new("سینه مرغ بدون استخوان پاک‌شده", "boneless-chicken-breast-1kg", "SKU-MEA-002", "meat-and-poultry", null, "تازه‌چین", 115000, 125000, "کیلوگرم", 1.0, "دمای یخچال", "سینه مرغ بی‌پوست و بی‌استخوان رژیمی و پرپروتئین", "سینه مرغ تازه و بهداشتی مناسب برای انواع خوراک رژیمی، شنیسل، فیله سوخاری و جوجه کباب.", "🍗", "#ffe4e6", "#e11d48", true),
            new("فیله مرغ ممتاز تازه ۹۰۰ گرم", "fresh-chicken-fillet-900g", "SKU-MEA-003", "meat-and-poultry", null, "تازه‌چین", 135000, null, "بسته", 0.9, "دمای یخچال", "فیله مرغ لطیف بدون چربی برش خورده بهداشتی", "فیله سینه مرغ بسیار نرم و زودپز، سرشار از پروتئین خالص مناسب جوجه چینی و استیک مرغ.", "🍗", "#ffe4e6", "#be123c"),
            new("گوشت چرخ‌کرده مخلوط ۱ کیلوگرم", "ground-meat-mix-1kg", "SKU-MEA-004", "meat-and-poultry", null, "تازه‌چین", 280000, 310000, "کیلوگرم", 1.0, "یخچال یا فریزر", "مخلوط گوشت گوساله و قلوه‌گاه گوسفندی بدون چربی اضافه", "گوشت چرخ‌کرده تازه با چربی زیر ۲۰ درصد، مناسب کباب کوبیده، ماکارونی، کتلت و پاستا.", "🥩", "#fee2e2", "#991b1b", true),
            new("گوشت راسته گوساله پاک‌شده ۱ کیلوگرم", "beef-tenderloin-1kg", "SKU-MEA-005", "meat-and-poultry", null, "تازه‌چین", 340000, null, "کیلوگرم", 1.0, "یخچال", "راسته گوساله جوان بدون استخوان و بدون رگ", "گوشت راسته گوساله مناسب برای کباب برگ مجلسی، استیک گوشت و بیف استروگانف.", "🥩", "#fee2e2", "#7f1d1d"),
            new("ران گوسفندی بدون چربی ۱ کیلوگرم", "lamb-leg-1kg", "SKU-MEA-006", "meat-and-poultry", null, "تازه‌چین", 390000, 420000, "کیلوگرم", 1.0, "یخچال", "ران گوسفندی پرواری جوان با قلم مغزدار", "گوشت ران گوسفندی لذیذ و زودپز مناسب باقالی‌پلو با گوشت، چلوگوشت مجلسی و ته چین.", "🍖", "#fecdd3", "#9f1239", true),
            new("گوشت خورشتی گوسفندی تازه ۱ کیلوگرم", "lamb-stew-meat-1kg", "SKU-MEA-007", "meat-and-poultry", null, "تازه‌چین", 370000, null, "کیلوگرم", 1.0, "یخچال", "گوشت خردشده خورشتی گوسفندی بدون استخوان", "تکه‌های خردشده لقمه‌ای آماده طبخ برای خورش قورمه‌سبزی، قیمه و فسنجان.", "🥩", "#ffe4e6", "#881337"),
            new("گردن گوسفندی ممتاز ۱ کیلوگرم", "lamb-neck-1kg", "SKU-MEA-008", "meat-and-poultry", null, "تازه‌چین", 320000, null, "کیلوگرم", 1.0, "یخچال", "گردن گوسفندی با استخوان و چربی متعادل بسیار لذیذ", "گردن گوسفندی مغزپخت مناسب برای باقالی‌پلو سنتی و آبگوشت اصیل ایرانی.", "🍖", "#ffe4e6", "#9f1239"),

            // Category 5: fish-and-seafood (6)
            new("ماهی قزل‌آلا تازه پاک‌شده ۱ کیلوگرم", "fresh-trout-1kg", "SKU-SEA-001", "fish-and-seafood", null, "تازه‌چین", 130000, 145000, "کیلوگرم", 1.0, "دمای یخچال", "قزل‌آلا صید روز رنگین‌کمان تخلیه شده بهداشتی", "ماهی قزل‌آلا پرورشی در آب زلال با بافت گوشتی ترد، غنی از امگا ۳ و بدون بوی زهم.", "🐟", "#cffafe", "#0891b2", true),
            new("فیله سالمون نروژی ۵۰۰ گرم", "salmon-fillet-500g", "SKU-SEA-002", "fish-and-seafood", null, "تازه‌چین", 210000, null, "بسته", 0.5, "فریزر (منفی ۱۸)", "فیله ماهی سالمون صورتی بدون تیغ منجمد با کیفیت عالی", "سالمون وارداتی سرشار از چربی‌های غیراشباع مفید قلب و عروق مناسب گریل و باربیکیو.", "🍣", "#ffe4e6", "#f43f5e", true),
            new("میگو دریایی خلیج فارس پاک‌شده ۵۰۰ گرم", "sea-shrimp-cleaned-500g", "SKU-SEA-003", "fish-and-seafood", null, "تازه‌چین", 185000, 205000, "بسته", 0.5, "فریزر", "میگو سایز ۳۰-۴۰ رگ‌گیری شده بدون سر و پوست", "میگوی مرغوب جنوب با ارزش غذایی فوق‌العاده مناسب برای قلیه‌میگو، میگو سوخاری و پلو میگو.", "🦐", "#ffedd5", "#ea580c", true),
            new("فیله ماهی تیلاپیا ۹۰۰ گرم", "tilapia-fillet-900g", "SKU-SEA-004", "fish-and-seafood", null, "تازه‌چین", 140000, null, "بسته", 0.9, "فریزر", "فیله ماهی تیلاپیا سفید بدون استخوان و تیغ", "ماهی تیلاپیا گوشت سفید با پخت سریع و آسان بدون استخوان مناسب کودکان و خانواده.", "🐟", "#e0f2fe", "#0284c7"),
            new("ماهی سفید خزر شکم‌خالی ۱ کیلوگرم", "caspian-white-fish-1kg", "SKU-SEA-005", "fish-and-seafood", null, "تازه‌چین", 290000, null, "کیلوگرم", 1.0, "یخچال یا فریزر", "ماهی سفید دریای خزر صید پاییزه دستچین", "ماهی سفید خزر نماد سبزی‌پلو با ماهی شب عید، با بافت لذیذ و گوشت معطر دریایی.", "🐟", "#cffafe", "#0e7490"),
            new("فیله ماهی شیر خلیج فارس ۱ کیلوگرم", "king-croaker-fillet-1kg", "SKU-SEA-006", "fish-and-seafood", null, "تازه‌چین", 260000, null, "کیلوگرم", 1.0, "فریزر", "استیک و فیله ماهی شیر جنوب بدون تیغ ریز", "ماهی شیر جنوب با گوشت فشرده و بی‌استخوان، عالی برای سرخ کردن در روغن کنجد و قلیه ماهی.", "🦈", "#cffafe", "#155e75"),

            // Category 6: bread-and-bakery (8)
            new("نان باگت سنتی فرانسوی", "french-baguette-bread", "SKU-BAK-001", "bread-and-bakery", null, "تازه‌چین", 15000, null, "عدد", 0.3, "محیط خشک", "نان باگت برشته با مغز پوک و پوسته ترد", "نان باگت نیمه‌حجیم پخت روز مناسب تهیه انواع ساندویچ گرم و سرد کالباس، همبرگر و سوسیس.", "🥖", "#fef3c7", "#f59e0b"),
            new("نان تست هفت‌غله طلایی ۴۰۰ گرم", "seven-grain-toast-bread", "SKU-BAK-002", "bread-and-bakery", null, "تازه‌چین", 38000, null, "بسته", 0.4, "محیط خشک یا یخچال", "نان تست سبوس‌دار حاوی دانه‌های کنجد، جو و کتان", "نان تست پروتئینه با هضم آسان سرشار از فیبر گیاهی مناسب صبحانه و ساندویچ تست پنیر.", "🍞", "#fef3c7", "#d97706", true),
            new("نان تافتون سنتی تازه بسته ۵ عددی", "traditional-taftoon-pack", "SKU-BAK-003", "bread-and-bakery", null, "تازه‌چین", 18000, null, "بسته", 0.5, "محیط خنک", "نان تافتون تنوری با کنجد مرغوب و آرد سبوس‌دار", "نان تافتون خوش‌خوراک و نرم بدون ضایعات مناسب انواع لقمه، دیزی و صبحانه.", "🫓", "#ffedd5", "#b45309"),
            new("نان لواش سنتی بسته ۱۰ عددی", "traditional-lavash-pack", "SKU-BAK-004", "bread-and-bakery", null, "تازه‌چین", 12000, null, "بسته", 0.4, "محیط خنک", "نان لواش نازک و تازه پخت روز", "نان لواش مرغوب با بافت نرم و بدون سوختگی، مناسب انواع خوراک روزمره و ساندویچ خانگی.", "🫓", "#ffedd5", "#9a3412"),
            new("کیک صبحانه مغزدار موزی میهن", "mihan-banana-cake", "SKU-BAK-005", "bread-and-bakery", "mihan", "میهن", 12000, null, "عدد", 0.1, "محیط خنک", "کیک نرم اسفنجی با کرم طبیعی موز", "کیک صبحانه مقوی میهن با اسفنج لطیف مناسب میان‌وعده همراه چای و شیر.", "🧁", "#fef9c3", "#ca8a04"),
            new("کرواسان فرانسوی کره‌ای بسته ۲ عددی", "butter-croissant-pack-2", "SKU-BAK-006", "bread-and-bakery", null, "تازه‌چین", 28000, 32000, "بسته", 0.2, "محیط خنک", "کرواسان لایه‌ای ترد با عطر ناب کره حیوانی", "شیرینی کرواسان لذیذ مناسب صبحانه‌های لوکس با قهوه و شکلات صبحانه.", "🥐", "#fef3c7", "#f59e0b", true),
            new("بیسکویت پذیرایی کرمدار کاکائویی", "creme-biscuit-box", "SKU-BAK-007", "bread-and-bakery", null, "تازه‌چین", 45000, null, "جعبه", 0.5, "محیط خشک", "بیسکویت ساندویچی ترد با کرم شکلاتی تلخ", "جعبه بیسکویت پذیرایی درجه یک مناسب مهمانی‌ها و جلسات کاری.", "🍪", "#fef3c7", "#78350f"),
            new("کوکی شکلاتی گردویی بسته ۴ عددی", "chocolate-walnut-cookie-pack", "SKU-BAK-008", "bread-and-bakery", null, "تازه‌چین", 35000, null, "بسته", 0.3, "محیط خنک", "کوکی نرم با تکه‌های شکلات چیپسی بلژیکی و مغز گردو", "کوکی‌های خانگی تازه با تکه‌های درشت شکلات ذوب‌شده، بی‌نهایت لذیذ و باکیفیت.", "🍪", "#fef3c7", "#b45309"),

            // Category 7: rice-and-grains (8)
            new("برنج طارم هاشمی درجه یک طبیعت ۵ کیلوگرم", "tabiat-hashemi-rice-5kg", "SKU-RIC-001", "rice-and-grains", "tabiat", "طبیعت", 480000, 520000, "کیسه", 5.0, "محیط خشک و تاریک", "برنج کشت دوم طارم هاشمی معطر مازندران الک‌شده", "برنج ایرانی طارم هاشمی با قدکشیدن فوق‌العاده و عطر ماندگار، دانه‌های یکدست بدون خورده و شکسته.", "🍚", "#fef9c3", "#ca8a04", true),
            new("برنج دمسیاه اصیل گلستان ۵ کیلوگرم", "golestan-demsiah-rice-5kg", "SKU-RIC-002", "rice-and-grains", "golestan", "گلستان", 520000, null, "کیسه", 5.0, "محیط خشک و خنک", "برنج دمسیاه گیلان گلستان سورت‌شده با فناوری لیزری", "برنج ممتاز دمسیاه گیلان سرآمد برنج‌های مجلسی ایرانی با ری و پخت استثنایی.", "🍚", "#fef9c3", "#a16207", true),
            new("برنج باسماتی هندی خاطره ۱۰ کیلوگرم", "khatereh-indian-rice-10kg", "SKU-RIC-003", "rice-and-grains", null, "تازه‌چین", 620000, null, "کیسه", 10.0, "محیط خشک", "برنج دانه بلند هندی درجه یک با پخت تضمینی", "برنج خاطره کیسه ۱۰ کیلویی دانه بلند ۱۱۲۱ مناسب مهمانی‌های پرجمعیت با قدکشی بی‌نظیر.", "🍚", "#fef3c7", "#d97706"),
            new("برنج فجر معطر گلستان ۵ کیلوگرم", "golestan-fajr-rice-5kg", "SKU-RIC-004", "rice-and-grains", "golestan", "گلستان", 360000, 390000, "کیسه", 5.0, "محیط خشک", "برنج فجر گرگان خوش‌پخت و معطر اقتصادی", "برنج فجر درجه یک گلستان با کیفیت پخت عالی و قیمت مناسب برای مصرف روزمره خانوار.", "🍚", "#fef9c3", "#eab308"),
            new("جو دوسر پرک ارگانیک ۵۰۰ گرم", "oat-flakes-500g", "SKU-RIC-005", "rice-and-grains", null, "تازه‌چین", 48000, null, "بسته", 0.5, "محیط خشک", "جو دوسر پرک صبحانه فوری غنی از بتاگلوکان", "جو دوسر مناسب برای تهیه اوتمیل، انواع معجون رژیمی و اسموتی با خواص عالی لاغری.", "🥣", "#fef3c7", "#f59e0b"),
            new("جو پرک سوپی گلستان ۵۰۰ گرم", "golestan-rolled-barley-500g", "SKU-RIC-006", "rice-and-grains", "golestan", "گلستان", 25000, null, "بسته", 0.5, "محیط خشک", "جو پرک زودپز پاک‌شده مناسب سوپ جو", "جو پرک گلستان با لعاب عالی و زمان پخت کوتاه برای پخت سوپ‌های مقوی زمستانی.", "🥣", "#fef3c7", "#b45309"),
            new("گندم پوست‌کنده حلیم ۹۰۰ گرم", "hulled-wheat-900g", "SKU-RIC-007", "rice-and-grains", "golestan", "گلستان", 32000, null, "بسته", 0.9, "محیط خشک", "گندم مرغوب بومی بوجاری‌شده برای حلیم", "گندم حلیمی با پخت یکدست و کشسانی عالی برای تهیه حلیم بوقلمون و گوسفندی سنتی.", "🌾", "#ffedd5", "#78350f"),
            new("بلغور جو و گندم ۹۰۰ گرم", "barley-bulgur-900g", "SKU-RIC-008", "rice-and-grains", "golestan", "گلستان", 28000, null, "بسته", 0.9, "محیط خشک", "بلغور طبیعی خردشده مناسب آش و سوپ", "بلغور گندم و جو گلستان تمیز و پاک‌شده بدون ناخالصی با ارزش غذایی فراوان.", "🌾", "#ffedd5", "#9a3412"),

            // Category 8: legumes-and-nuts (8)
            new("عدس سبز درشت پاک‌شده گلستان ۹۰۰ گرم", "golestan-green-lentils-900g", "SKU-LEG-001", "legumes-and-nuts", "golestan", "گلستان", 78000, 85000, "بسته", 0.9, "محیط خشک", "عدس سبز دستچین بوجاری‌شده زودپز", "عدس گلستان با پوست نازک و بدون سنگریزه سرشار از آهن طبیعی، مناسب عدس‌پلو و عدسی صبحانه.", "🫘", "#ffedd5", "#d97706", true),
            new("لوبیا چیتی دست‌چین گلستان ۹۰۰ گرم", "golestan-pinto-beans-900g", "SKU-LEG-002", "legumes-and-nuts", "golestan", "گلستان", 95000, null, "بسته", 0.9, "محیط خشک", "لوبیا چیتی خمین درشت با لعاب بالا", "لوبیا چیتی اعلا بدون کرم‌خوردگی، مناسب برای خوراک لوبیا با قارچ و قورمه‌سبزی مجلسی.", "🫘", "#ffedd5", "#b45309", true),
            new("لپه تبریزی آذرشهر گلستان ۹۰۰ گرم", "golestan-split-peas-900g", "SKU-LEG-003", "legumes-and-nuts", "golestan", "گلستان", 85000, null, "بسته", 0.9, "محیط خشک", "لپه زردرنگ ریز آذرشهر زودپز بدون وا‌رفتن", "لپه تبریز گلستان یکدست و خوش‌پخت با عطر و طعم فوق‌العاده برای خورش قیمه بادمجان.", "🫘", "#fef3c7", "#f59e0b"),
            new("نخود آبگوشتی کرمانشاه گلستان ۹۰۰ گرم", "golestan-chickpeas-900g", "SKU-LEG-004", "legumes-and-nuts", "golestan", "گلستان", 72000, null, "بسته", 0.9, "محیط خشک", "نخود دانه درشت سفید کرمانشاه با پخت سریع", "نخود درجه یک مناسب دیزی، آش رشته و فلافل خانگی با دانه‌های تمیز و غربال‌شده.", "🫘", "#ffedd5", "#ca8a04"),
            new("لوبیا قرمز قلمی گلستان ۹۰۰ گرم", "golestan-kidney-beans-900g", "SKU-LEG-005", "legumes-and-nuts", "golestan", "گلستان", 82000, null, "بسته", 0.9, "محیط خشک", "لوبیا قرمز جگری خوش‌رنگ زودپز", "لوبیا قرمز قلمی خوش‌لعاب با دانه‌های یکدست مناسب پخت خورش قورمه‌سبزی اصیل.", "🫘", "#ffe4e6", "#be123c"),
            new("پسته اکبری اعلا شور ۵۰۰ گرم", "salted-akbari-pistachio-500g", "SKU-LEG-006", "legumes-and-nuts", null, "تازه‌چین", 390000, 430000, "بسته", 0.5, "محیط خشک و خنک", "پسته خندان کشیده اکبری رفسنجان زعفرانی", "پسته اکبری دستچین لوکس با برشته‌کاری عالی و نمک کم، مناسب پذیرایی مجالس.", "🥜", "#dcfce7", "#15803d", true),
            new("مغز گردو تویسرکان اعلا ۵۰۰ گرم", "tuyserkan-walnut-kernels-500g", "SKU-LEG-007", "legumes-and-nuts", null, "تازه‌چین", 280000, 310000, "بسته", 0.5, "یخچال", "مغز گردو سفید چرب و معطر تویسرکان", "مغز گردو ایرانی امساله بدون تلخی با چربی فراوان مناسب صبحانه با پنیر و خورش فسنجان.", "🥜", "#ffedd5", "#78350f", true),
            new("بادام هندی خام درجه یک ۴۰۰ گرم", "raw-cashews-400g", "SKU-LEG-008", "legumes-and-nuts", null, "تازه‌چین", 260000, null, "بسته", 0.4, "محیط خشک", "بادام هندی دانه درشت بدون نمک و شستگی", "بادام هندی اعلا با بافت کره‌ای و تازه غنی از منیزیم و زینک مناسب میان‌وعده سالم.", "🥜", "#ffedd5", "#a16207"),

            // Category 9: pasta-and-canned (8)
            new("ماکارونی اسپاگتی ۱.۲ زر ماکارون ۷۰۰ گرم", "zar-spaghetti-1-2-700g", "SKU-PAS-001", "pasta-and-canned", "zar-macaron", "زر ماکارون", 18500, null, "بسته", 0.7, "محیط خشک", "اسپاگتی قطر ۱.۲ تهیه‌شده از سمولینای گندم دوروم", "ماکارونی محبوب ایرانی با بافت محکم پس از جوشیدن و طعم نوستالژیک با ته‌دیگ سیب‌زمینی.", "🍝", "#ffedd5", "#ea580c", true),
            new("ماکارونی فرمی پروانه‌ای زر ماکارون ۵۰۰ گرم", "zar-farfalle-pasta-500g", "SKU-PAS-002", "pasta-and-canned", "zar-macaron", "زر ماکارون", 16000, null, "بسته", 0.5, "محیط خشک", "پاستا پروانه‌ای شکل‌دار مناسب سالاد ماکارونی", "پاستا فرمی زر ماکارون با آرد غنی‌شده و شکل زیبا و اشتهابرانگیز برای کودکان.", "🍝", "#ffedd5", "#f97316"),
            new("پاستا پنه ریگاته زر ماکارون ۵۰۰ گرم", "zar-penne-rigate-500g", "SKU-PAS-003", "pasta-and-canned", "zar-macaron", "زر ماکارون", 17000, null, "بسته", 0.5, "محیط خشک", "پاستا پنه شیاردار برای سس آلفردو و پستو", "پنه ریگاته با شیارهای استاندارد جهت جذب کامل سس خامه‌ای مرغ و قارچ.", "🍝", "#ffedd5", "#d97706"),
            new("رب گوجه‌فرنگی طبیعت قوطی ۸۰۰ گرم", "tabiat-tomato-paste-800g", "SKU-PAS-004", "pasta-and-canned", "tabiat", "طبیعت", 55000, 62000, "قوطی", 0.8, "محیط خشک یا یخچال پس از باز شدن", "رب گوجه‌فرنگی غلیظ با بریکس استاندارد و رنگ طبیعی", "رب طبیعت با رنگ قرمز شفاف، غلظت عالی و بدون مواد نگه‌دارنده جهت لعاب و طعم‌دهی غذا.", "🥫", "#fee2e2", "#dc2626", true),
            new("کنسرو تن ماهی در روغن زیتون طبیعت ۱۸۰ گرم", "tabiat-tuna-olive-oil-180g", "SKU-PAS-005", "pasta-and-canned", "tabiat", "طبیعت", 62000, 69000, "قوطی", 0.18, "محیط خنک", "فیله ماهی هوور تکه‌ای در روغن زیتون بکر", "تن ماهی سلامت‌محور طبیعت با فیله‌های درشت و یکدست، بدون بو، سرشار از پروتئین.", "🐟", "#fef9c3", "#ca8a04", true),
            new("کنسرو ذرت شیرین طبیعت ۴۰۰ گرم", "tabiat-sweet-corn-400g", "SKU-PAS-006", "pasta-and-canned", "tabiat", "طبیعت", 34000, null, "قوطی", 0.4, "محیط خنک", "دانه‌های ذرت ترد و شیرین بدون قند مصنوعی", "کنسرو ذرت طلایی آماده مصرف مناسب انواع سالاد فصل، سالاد کلم، پیتزا و ذرت مکزیکی.", "🌽", "#fef9c3", "#f59e0b"),
            new("کنسرو نخود فرنگی طبیعت ۴۰۰ گرم", "tabiat-green-peas-400g", "SKU-PAS-007", "pasta-and-canned", "tabiat", "طبیعت", 28000, null, "قوطی", 0.4, "محیط خنک", "نخود فرنگی تازه نرم و سبز بدون مواد نگهدارنده", "نخود فرنگی آماده طبخ مناسب برای سالاد الویه، سوپ و خورش مرغ.", "🫛", "#dcfce7", "#16a34a"),
            new("کنسرو لوبیا چیتی با قارچ طبیعت ۴۲۰ گرم", "tabiat-baked-beans-mushroom", "SKU-PAS-008", "pasta-and-canned", "tabiat", "طبیعت", 36000, null, "قوطی", 0.42, "محیط خنک", "خوراک لوبیا چیتی در سس گوجه‌فرنگی غلیظ با اسلایس قارچ", "غذای آماده سریع و مقوی با لعاب عالی و طعم دلپذیر برای صبحانه و شام فوری.", "🍲", "#ffedd5", "#c2410c"),

            // Category 10: beverages (8)
            new("آب معدنی دماوند بطری ۱.۵ لیتر", "damavand-mineral-water-1-5l", "SKU-BEV-001", "beverages", null, "تازه‌چین", 8000, null, "بطری", 1.5, "محیط خنک", "آب معدنی طبیعی سرچشمه کوهپایه دماوند", "آب معدنی گوارا با املاح متعادل و بدون نیترات، سرشار از زلالی کوهساران.", "💧", "#e0f2fe", "#0284c7"),
            new("آب پرتقال طبیعی پالپ‌دار سن‌ایچ ۱ لیتر", "sunich-pulp-orange-juice-1l", "SKU-BEV-002", "beverages", "sunich", "سن‌ایچ", 42000, 48000, "پاکت", 1.0, "یخچال", "آبمیوه ۱۰۰٪ طبیعی همراه با تکه‌های طبیعی پرتقال", "نوشیدنی شاداب و خنک سن‌ایچ بدون شکر افزوده، غنی از ویتامین ث برای پذیرایی و صبحانه.", "🧃", "#ffedd5", "#f97316", true),
            new("آب آلبالو طبیعی سن‌ایچ ۱ لیتر", "sunich-sour-cherry-juice-1l", "SKU-BEV-003", "beverages", "sunich", "سن‌ایچ", 45000, null, "پاکت", 1.0, "یخچال", "آب آلبالو ترش و ملس با عصاره خالص آلبالوی بومی", "نوشیدنی خوش‌رنگ و نشاط‌آور ضدعطش با خواص عالی برای تصفیه خون و رفع تشنگی.", "🧃", "#ffe4e6", "#e11d48"),
            new("نوشابه گازدار کوکاکولا بطری ۱.۵ لیتر", "coca-cola-bottle-1-5l", "SKU-BEV-004", "beverages", null, "تازه‌چین", 26000, null, "بطری", 1.5, "محیط خنک", "نوشابه کولا گازدار طعم اصیل خاطره‌انگیز", "نوشابه گازدار کوکاکولا خنک و گازدار مکمل عالی ساندویچ، پیتزا و انواع کباب.", "🥤", "#fee2e2", "#b91c1c"),
            new("چای سیلان قوطی فلزی گلستان ۵۰۰ گرم", "golestan-ceylon-tea-metal-500g", "SKU-BEV-005", "beverages", "golestan", "گلستان", 195000, 215000, "قوطی", 0.5, "محیط خشک", "چای سیاه شکسته سیلان با رنگ یاقوتی و عطر اصیل", "چای ممتاز خارجی گلستان در بسته‌بندی لوکس قوطی فلزی با دم‌کشی بی‌نظیر برای دورهمی‌ها.", "☕", "#ffedd5", "#9a3412", true),
            new("چای ارل گری هندوستان گلستان ۵۰۰ گرم", "golestan-earl-grey-tea-500g", "SKU-BEV-006", "beverages", "golestan", "گلستان", 180000, null, "بسته", 0.5, "محیط خشک", "چای معطر هندوستان با اسانس طبیعی ترنج (برگاموت)", "چای خوش‌عطر ارل گری با طعم آرامش‌بخش و رنگ گیرا مناسب ساعات عصرانه.", "☕", "#ffedd5", "#78350f"),
            new("ماءالشعیر کلاسیک شمس بطری ۱ لیتر", "shams-classic-malt-1l", "SKU-BEV-007", "beverages", null, "تازه‌چین", 22000, null, "بطری", 1.0, "یخچال", "ماءالشعیر بدون الکل مالت تلخ سنتی", "نوشیدنی جو و مالت کلاسیک سرشار از ویتامین‌های گروه ب، سلامت‌بخش کلیه و بدن.", "🍺", "#fef3c7", "#d97706"),
            new("شربت سکنجبین سنتی سن‌ایچ ۱ لیتر", "sunich-sekanjabin-syrup-1l", "SKU-BEV-008", "beverages", "sunich", "سن‌ایچ", 58000, null, "بطری", 1.0, "محیط خنک", "شربت غلیظ سکنجبین با طعم سرکه و نعناع", "شربت اصیل ایرانی برای پذیرایی تابستان و مصرف کنار کاهو سنتی.", "🍹", "#dcfce7", "#15803d"),

            // Category 11: snacks-and-sweets (8)
            new("شکلات تلخ ۷۸٪ کاله بار ۱۰۰ گرم", "kalleh-dark-chocolate-78-100g", "SKU-SNA-001", "snacks-and-sweets", "kalleh", "کاله", 32000, null, "بسته", 0.1, "محیط خنک", "شکلات تخته‌ای دارک با درصد خلوص کاکائوی بالا", "شکلات تلخ کاله غنی از فلاونوئید و آنتی‌اکسیدان مناسب رژیم کتو و همراهی با قهوه.", "🍫", "#ffedd5", "#451a03", true),
            new("شکلات صبحانه فندقی فرمند ۳۵۰ گرم", "farmand-hazelnut-spread-350g", "SKU-SNA-002", "snacks-and-sweets", null, "تازه‌چین", 68000, 75000, "شیشه", 0.35, "محیط خنک", "کرم کاکائو فندقی با بافت نرم و مالش‌پذیر", "شکلات صبحانه لذیذ فرمند همراه با تکه‌های فندق برشته برای آغاز پرانرژی روز.", "🍫", "#ffedd5", "#78350f", true),
            new("پفک طلایی چی‌توز ۱۰۰ گرم", "cheetoz-golden-curls-100g", "SKU-SNA-003", "snacks-and-sweets", null, "تازه‌چین", 12000, null, "بسته", 0.1, "محیط خشک", "اسنک پنیری حجیم‌شده با طعم پنیر چدار اصیل", "پفک نوستالژیک چی‌توز با رنگ اشتهاآور و پنیر خوشمزه بدون رنگ مصنوعی.", "🍿", "#ffedd5", "#ea580c"),
            new("چیپس کتل نمک دریایی چی‌توز ۱۱۰ گرم", "cheetoz-kettle-sea-salt-110g", "SKU-SNA-004", "snacks-and-sweets", null, "تازه‌چین", 25000, null, "بسته", 0.11, "محیط خشک", "چیپس سنتی برشته با ورقه‌های ضخیم و نمک دریا", "چیپس کرانچی کتل پخته‌شده به روش دست‌ساز با تردی مضاعف و روغن بهینه.", "🥔", "#fef3c7", "#f59e0b"),
            new("بیسکویت ساقه طلایی مینو ۲۰۰ گرم", "saghetalaei-wheat-biscuit-200g", "SKU-SNA-005", "snacks-and-sweets", null, "تازه‌چین", 14000, null, "بسته", 0.2, "محیط خشک", "بیسکویت سبوس‌دار گندم کامل با فیبر فراوان", "بیسکویت اصیل ساقه طلایی محبوب ایرانیان، سیرکننده و سازگار با سیستم گوارش.", "🍪", "#ffedd5", "#b45309"),
            new("ویفر موزی مینو ۱۵۰ گرم", "mino-banana-wafer-150g", "SKU-SNA-006", "snacks-and-sweets", null, "تازه‌چین", 11000, null, "بسته", 0.15, "محیط خشک", "ویفر ترد چندلایه با کرم میوه‌ای موز", "ویفر سنتی مینو خاطره‌انگیز و سبک برای میان‌وعده عصرگاهی دانش‌آموزان.", "🧇", "#fef9c3", "#eab308"),
            new("آدامس بدون قند موزی فایو ۱۵ عددی", "five-sugarfree-gum", "SKU-SNA-007", "snacks-and-sweets", null, "تازه‌چین", 18000, null, "بسته", 0.05, "محیط خنک", "آدامس استیک بدون شکر با ماندگاری طولانی طعم", "آدامس با عصاره خنک‌کننده دهان و دندان محافظت‌کننده از مینای دندان.", "🍬", "#dcfce7", "#10b981"),
            new("پاستیل میوه‌ای خرسی هاریبو ۸۰ گرم", "haribo-goldbears-80g", "SKU-SNA-008", "snacks-and-sweets", null, "تازه‌چین", 28000, null, "بسته", 0.08, "محیط خنک", "پاستیل ژلاتینی رنگارنگ با آبمیوه طبیعی", "پاستیل‌های خرسی خوش‌طعم و الاستیک مناسب شادی و سرگرمی کودکان.", "🧸", "#ffe4e6", "#f43f5e"),

            // Category 12: frozen-foods (6)
            new("سیب‌زمینی خلال نیمه‌آماده منجمد ب.آ ۷۵۰ گرم", "ba-french-fries-frozen-750g", "SKU-FRO-001", "frozen-foods", null, "تازه‌چین", 52000, 58000, "بسته", 0.75, "فریزر (منفی ۱۸)", "فرنچ فرایز نیمه‌سرخ‌شده ترد منجمد به روش IQF", "خلال سیب‌زمینی یکدست آماده سرخ‌کردن در ۵ دقیقه با تردی بیرونی و نرمی درونی.", "🍟", "#fef3c7", "#f59e0b", true),
            new("فلافل سنتی منجمد آماده طبخ ۹۰۰ گرم", "frozen-traditional-falafel-900g", "SKU-FRO-002", "frozen-foods", null, "تازه‌چین", 48000, null, "بسته", 0.9, "فریزر", "فلافل اصیل جنوبی با نخود مرغوب و ادویه مخصوص", "فلافل خوش‌طعم و تند جنوبی آماده برای برشته‌کاری سریع در روغن داغ.", "🧆", "#ffedd5", "#b45309"),
            new("همبرگر ۹۰٪ گوشت قرمز ممتاز ب.آ بسته ۴ عددی", "ba-beef-burger-90-pack4", "SKU-FRO-003", "frozen-foods", null, "تازه‌چین", 140000, 160000, "بسته", 0.5, "فریزر", "برگر دست‌ساز با ۹۰ درصد گوشت خالص گوساله", "همبرگر آبدار با ادویه‌های ملایم و درصد بالای گوشت برای تجربه برگر رستورانی در خانه.", "🍔", "#ffe4e6", "#991b1b", true),
            new("باقلا سبز پاک‌شده منجمد ۵۰۰ گرم", "frozen-green-fava-beans-500g", "SKU-FRO-004", "frozen-foods", null, "تازه‌چین", 45000, null, "بسته", 0.5, "فریزر", "باقلا سبز پوست‌کنده تازه دون‌شده", "باقلا سبز تازه منجمد شده به روش سریع مناسب برای باقالی‌پلو با گوشت مجلسی.", "🫛", "#dcfce7", "#16a34a"),
            new("ذرت شیرین منجمد آماده ۴۰۰ گرم", "frozen-sweet-corn-400g", "SKU-FRO-005", "frozen-foods", null, "تازه‌چین", 32000, null, "بسته", 0.4, "فریزر", "دانه‌های ذرت ترد منجمد آماده مصرف سالاد و سوپ", "ذرت شیرین منجمد بدون یخ‌زدگی سطحی با حفظ کامل ویتامین‌ها و قند طبیعی.", "🌽", "#fef9c3", "#ca8a04"),
            new("بستنی وانیلی سنتی زعفرانی میهن ۱ کیلوگرم", "mihan-vanilla-icecream-1kg", "SKU-FRO-006", "frozen-foods", "mihan", "میهن", 48000, 54000, "ظرف", 1.0, "فریزر", "بستنی ظرفی خانوادگی میهن با خامه تازه و وانیل", "بستنی خامه‌ای پرطرفدار میهن دسری خنک و دلپذیر برای تمام فصول.", "🍨", "#fef9c3", "#facc15", true),

            // Category 13: detergents-and-hygiene (8)
            new("مایع ظرفشویی لیمویی پریل ۱۰۰۰ گرم", "pril-lemon-dishwashing-1000g", "SKU-DET-001", "detergents-and-hygiene", null, "تازه‌چین", 45000, null, "بطری", 1.0, "محیط خشک", "مایع ظرفشویی غلیظ با قدرت چربی‌زدایی عمیق و رایحه لیمو", "پریل با فرمولاسیون پیشرفته چربی‌سوز فوری حتی در آب سرد و محافظ پوست دست.", "🧴", "#fef9c3", "#ca8a04", true),
            new("ژل ماشین ظرفشویی طلایی پرسیل ۱۰۰۰ میلی‌لیتر", "persil-dishwasher-gel-1000ml", "SKU-DET-002", "detergents-and-hygiene", "persil", "پرسیل", 165000, 185000, "بطری", 1.0, "محیط خشک", "ژل همه در یک با جلادهنده و نمک مخصوص ماشین", "ژل شستشوی پرسیل محافظ ظروف شیشه‌ای و استیل با درخشندگی خیره‌کننده و بدون رسوب.", "✨", "#dbeafe", "#0284c7", true),
            new("پودر لباسشویی دستی پرسیل ۵۰۰ گرم", "persil-hand-wash-powder-500g", "SKU-DET-003", "detergents-and-hygiene", "persil", "پرسیل", 24000, null, "جعبه", 0.5, "محیط خشک", "پودر شستشوی دستی با آنزیم‌های فعال لکه‌بر", "پودر دستی پرسیل کف کنترل‌شده و رایحه گل‌های بهاری با حفظ نرمی الیاف پارچه.", "🧼", "#dbeafe", "#2563eb"),
            new("مایع لباسشویی جنرال اکتیو ۲.۵ لیتر", "active-general-laundry-2-5l", "SKU-DET-004", "detergents-and-hygiene", null, "تازه‌چین", 125000, 140000, "گالن", 2.5, "محیط خشک", "مایع لباسشویی محافظ رنگ با رایحه دلنشین ماندگار", "مایع لباسشویی اکتیو مناسب انواع البسه تیره و روشن، مانع از بور شدن پارچه.", "🧴", "#ccfbf1", "#0d9488", true),
            new("مایع دستشویی کرمی پروتئینه سافتلن ۴۰۰ گرم", "softlan-creamy-handwash-400g", "SKU-DET-005", "detergents-and-hygiene", "softlan", "سافتلن", 32000, null, "بطری", 0.4, "محیط خشک", "مایع دستشویی حاوی مرطوب‌کننده و عصاره شیر و عسل", "مایع دستشویی سافتلن با کف کرمی لطیف و خاصیت آب‌رسانی جهت جلوگیری از خشکی پوست.", "🧴", "#f3e8ff", "#9333ea"),
            new("نرم‌کننده حوله و لباس بنفش سافتلن ۱ لیتر", "softlan-fabric-softener-1l", "SKU-DET-006", "detergents-and-hygiene", "softlan", "سافتلن", 38000, null, "بطری", 1.0, "محیط خشک", "مایع نرم‌کننده غلیظ ضدالکتریسیته ساکن با رایحه ماندگار", "سافتلن با اتوکشی آسان و رایحه گل‌های معطر، حوله و لباس را فوق‌العاده نرم و خوشبو می‌سازد.", "🌸", "#f3e8ff", "#7c3aed"),
            new("دستمال کاغذی جعبه‌ای ۲۰۰ برگ تنو", "teno-facial-tissue-box-200", "SKU-DET-007", "detergents-and-hygiene", null, "تازه‌چین", 26000, null, "جعبه", 0.25, "محیط خشک", "دستمال کاغذی ۲ لایه تیشو صد در صد خالص وارداتی", "دستمال جعبه‌ای تنو لطیف، ضدحساسیت و بسیار جاذب مناسب مصارف روزمره آرایشی و بهداشتی.", "🧻", "#f1f5f9", "#64748b"),
            new("مایع سفیدکننده غلیظ دامستوس ۷۵۰ میلی‌لیتر", "domestos-thick-bleach-750ml", "SKU-DET-008", "detergents-and-hygiene", null, "تازه‌چین", 36000, null, "بطری", 0.75, "محیط خنک دور از آفتاب", "وایتکس غلیظ چندمنظوره با قدرت میکروب‌کشی ۹۹.۹٪", "دامستوس غلیظ ضدعفونی‌کننده و سفیدکننده سطوح سرویس بهداشتی، سینک و کاشی و سرامیک.", "🧪", "#cffafe", "#0891b2")
        };
    }

    private static string ResolveSolutionRoot()
    {
        var dir = new DirectoryInfo(Directory.GetCurrentDirectory());
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "Shop.sln")))
        {
            dir = dir.Parent;
        }
        return dir?.FullName ?? Directory.GetCurrentDirectory();
    }
}

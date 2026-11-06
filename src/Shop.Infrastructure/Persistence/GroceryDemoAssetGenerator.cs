using System.Text;

namespace Shop.Infrastructure.Persistence;

public static class GroceryDemoAssetGenerator
{
    public static void EnsureSeedAssets(string rootDir, string webRootDir)
    {
        var seedDir = Path.Combine(rootDir, "seed-assets");
        var uploadsDir = Path.Combine(webRootDir, "uploads");

        var subDirs = new[] { "categories", "brands", "banners", "products" };
        foreach (var sub in subDirs)
        {
            Directory.CreateDirectory(Path.Combine(seedDir, sub));
            Directory.CreateDirectory(Path.Combine(uploadsDir, sub));
        }

        // 1. Categories (13 items)
        var categoryAssets = new[]
        {
            ("fresh-fruits", "میوه تازه", "🍎", "#fee2e2", "#fca5a5"),
            ("fresh-vegetables", "سبزیجات تازه", "🥦", "#dcfce7", "#86efac"),
            ("dairy-and-eggs", "لبنیات و تخم‌مرغ", "🧀", "#dbeafe", "#93c5fd"),
            ("meat-and-poultry", "گوشت و مرغ", "🥩", "#ffe4e6", "#fda4af"),
            ("fish-and-seafood", "ماهی و آبزیان", "🐟", "#cffafe", "#67e8f9"),
            ("bread-and-bakery", "نان و شیرینی", "🥐", "#fef3c7", "#fde047"),
            ("rice-and-grains", "برنج و غلات", "🌾", "#fef9c3", "#fef08a"),
            ("legumes-and-nuts", "حبوبات و خشکبار", "🥜", "#ffedd5", "#fdba74"),
            ("pasta-and-canned", "ماکارونی و کنسرو", "🥫", "#ffedd5", "#fb923c"),
            ("beverages", "نوشیدنی‌ها", "🧃", "#e0f2fe", "#7dd3fc"),
            ("snacks-and-sweets", "تنقلات و شکلات", "🍫", "#f3e8ff", "#d8b4fe"),
            ("frozen-foods", "مواد غذایی منجمد", "🧊", "#e0f2fe", "#38bdf8"),
            ("detergents-and-hygiene", "شوینده و بهداشت", "🧼", "#ccfbf1", "#5eead4")
        };

        foreach (var (slug, title, icon, color1, color2) in categoryAssets)
        {
            var svg = $@"<svg xmlns=""http://www.w3.org/2000/svg"" viewBox=""0 0 600 400"" width=""100%"" height=""100%"">
  <defs>
    <linearGradient id=""grad_{slug}"" x1=""0%"" y1=""0%"" x2=""100%"" y2=""100%"">
      <stop offset=""0%"" stop-color=""{color1}"" />
      <stop offset=""100%"" stop-color=""{color2}"" />
    </linearGradient>
    <filter id=""shadow"" x=""-10%"" y=""-10%"" width=""120%"" height=""120%"">
      <feDropShadow dx=""0"" dy=""6"" stdDeviation=""5"" flood-opacity=""0.15""/>
    </filter>
  </defs>
  <rect width=""600"" height=""400"" rx=""24"" fill=""url(#grad_{slug})"" />
  <circle cx=""300"" cy=""170"" r=""95"" fill=""white"" fill-opacity=""0.5"" />
  <text x=""300"" y=""185"" font-size=""85"" text-anchor=""middle"" dominant-baseline=""middle"" filter=""url(#shadow)"">{icon}</text>
  <rect x=""80"" y=""285"" width=""440"" height=""65"" rx=""16"" fill=""white"" fill-opacity=""0.95"" />
  <text x=""300"" y=""327"" font-family=""Vazirmatn, Tahoma, sans-serif"" font-size=""26"" font-weight=""bold"" fill=""#0f172a"" text-anchor=""middle"" direction=""rtl"">{title}</text>
</svg>";
            SaveAsset(seedDir, uploadsDir, $"categories/{slug}.svg", svg);
        }

        // 2. Brands (10 items)
        var brandAssets = new[]
        {
            ("kalleh", "کاله", "#e11d48", "Kalleh"),
            ("mihan", "میهن", "#2563eb", "Mihan"),
            ("pegah", "پگاه", "#0284c7", "Pegah"),
            ("zar-macaron", "زر ماکارون", "#d97706", "Zar Macaron"),
            ("tabiat", "طبیعت", "#16a34a", "Tabiat"),
            ("golestan", "گلستان", "#dc2626", "Golestan"),
            ("choopan", "چوپان", "#059669", "Choopan"),
            ("sunich", "سن‌ایچ", "#ea580c", "Sunich"),
            ("persil", "پرسیل", "#0284c7", "Persil"),
            ("softlan", "سافتلن", "#7c3aed", "Softlan")
        };

        foreach (var (slug, name, color, en) in brandAssets)
        {
            var svg = $@"<svg xmlns=""http://www.w3.org/2000/svg"" viewBox=""0 0 400 200"" width=""100%"" height=""100%"">
  <rect width=""400"" height=""200"" rx=""16"" fill=""#f8fafc"" stroke=""#e2e8f0"" stroke-width=""2"" />
  <circle cx=""85"" cy=""100"" r=""40"" fill=""{color}"" fill-opacity=""0.15"" />
  <circle cx=""85"" cy=""100"" r=""26"" fill=""{color}"" />
  <text x=""85"" y=""108"" font-family=""sans-serif"" font-size=""18"" font-weight=""bold"" fill=""white"" text-anchor=""middle"">★</text>
  <text x=""150"" y=""98"" font-family=""Vazirmatn, Tahoma, sans-serif"" font-size=""32"" font-weight=""900"" fill=""#0f172a"" direction=""rtl"">{name}</text>
  <text x=""150"" y=""132"" font-family=""sans-serif"" font-size=""15"" font-weight=""500"" fill=""#64748b"">{en}</text>
</svg>";
            SaveAsset(seedDir, uploadsDir, $"brands/{slug}.svg", svg);
        }

        // 3. Banners (4 items)
        var bannerAssets = new[]
        {
            ("banner-hero-fresh", "طراوت و تازگی مواد غذایی، هر روز در خانه شما", "ارسال اکسپرس زیر ۲ ساعت در تهران با تازه‌چین", "#15803d", "#166534", "🥬"),
            ("banner-hero-discount", "جشنواره تخفیف‌های پروتئین و لبنیات", "تا ۳۰٪ تخفیف روی منتخب محصولات کاله، میهن و پگاه", "#1e40af", "#1e3a8a", "🥛"),
            ("banner-mid-fruits", "میوه و سبزیجات تازه دستچین روز", "ضمانت ۱۰۰٪ سلامت، تازگی و بازگشت بی‌قیدوشرط کالا", "#c2410c", "#9a3412", "🍎"),
            ("banner-mid-pantry", "خرید آسان خواربار و مایحتاج روزانه خانه", "بهترین قیمت برنج طارم، روغن، پاستا و شوینده‌ها", "#0f766e", "#115e59", "🛒")
        };

        foreach (var (slug, title, subtitle, color1, color2, icon) in bannerAssets)
        {
            var svg = $@"<svg xmlns=""http://www.w3.org/2000/svg"" viewBox=""0 0 1200 450"" width=""100%"" height=""100%"">
  <defs>
    <linearGradient id=""bgrad_{slug}"" x1=""0%"" y1=""0%"" x2=""100%"" y2=""100%"">
      <stop offset=""0%"" stop-color=""{color1}"" />
      <stop offset=""100%"" stop-color=""{color2}"" />
    </linearGradient>
  </defs>
  <rect width=""1200"" height=""450"" rx=""28"" fill=""url(#bgrad_{slug})"" />
  <circle cx=""1050"" cy=""225"" r=""160"" fill=""white"" fill-opacity=""0.1"" />
  <text x=""1050"" y=""265"" font-size=""130"" text-anchor=""middle"">{icon}</text>
  <rect x=""80"" y=""80"" width=""180"" height=""38"" rx=""19"" fill=""white"" fill-opacity=""0.2"" />
  <text x=""170"" y=""104"" font-family=""Vazirmatn, Tahoma, sans-serif"" font-size=""15"" font-weight=""bold"" fill=""white"" text-anchor=""middle"">سوپرمارکت تازهچین</text>
  <text x=""80"" y=""190"" font-family=""Vazirmatn, Tahoma, sans-serif"" font-size=""44"" font-weight=""900"" fill=""white"" direction=""rtl"">{title}</text>
  <text x=""80"" y=""250"" font-family=""Vazirmatn, Tahoma, sans-serif"" font-size=""22"" font-weight=""400"" fill=""#f0fdf4"" direction=""rtl"">{subtitle}</text>
  <rect x=""80"" y=""310"" width=""200"" height=""54"" rx=""16"" fill=""white"" />
  <text x=""180"" y=""344"" font-family=""Vazirmatn, Tahoma, sans-serif"" font-size=""18"" font-weight=""bold"" fill=""{color1}"" text-anchor=""middle"">مشاهده محصولات</text>
</svg>";
            SaveAsset(seedDir, uploadsDir, $"banners/{slug}.svg", svg);
        }
    }

    public static void EnsureProductAsset(string rootDir, string webRootDir, string slug, string title, string icon, string unit, string brandName, string color1, string color2)
    {
        var seedDir = Path.Combine(rootDir, "seed-assets");
        var uploadsDir = Path.Combine(webRootDir, "uploads");

        var svg = $@"<svg xmlns=""http://www.w3.org/2000/svg"" viewBox=""0 0 600 600"" width=""100%"" height=""100%"">
  <defs>
    <linearGradient id=""pgrad_{slug}"" x1=""0%"" y1=""0%"" x2=""100%"" y2=""100%"">
      <stop offset=""0%"" stop-color=""{color1}"" />
      <stop offset=""100%"" stop-color=""{color2}"" />
    </linearGradient>
    <filter id=""pshadow"" x=""-10%"" y=""-10%"" width=""120%"" height=""120%"">
      <feDropShadow dx=""0"" dy=""8"" stdDeviation=""6"" flood-opacity=""0.15""/>
    </filter>
  </defs>
  <rect width=""600"" height=""600"" rx=""32"" fill=""url(#pgrad_{slug})"" />
  <circle cx=""300"" cy=""220"" r=""135"" fill=""white"" fill-opacity=""0.6"" />
  <text x=""300"" y=""250"" font-size=""110"" text-anchor=""middle"" dominant-baseline=""middle"" filter=""url(#pshadow)"">{icon}</text>
  <rect x=""35"" y=""410"" width=""530"" height=""145"" rx=""22"" fill=""white"" fill-opacity=""0.96"" />
  <text x=""300"" y=""465"" font-family=""Vazirmatn, Tahoma, sans-serif"" font-size=""26"" font-weight=""900"" fill=""#0f172a"" text-anchor=""middle"" direction=""rtl"">{title}</text>
  <rect x=""200"" y=""495"" width=""200"" height=""34"" rx=""17"" fill=""#f1f5f9"" />
  <text x=""300"" y=""518"" font-family=""Vazirmatn, Tahoma, sans-serif"" font-size=""15"" font-weight=""bold"" fill=""#0284c7"" text-anchor=""middle"" direction=""rtl"">برند {brandName} | {unit}</text>
</svg>";
        SaveAsset(seedDir, uploadsDir, $"products/{slug}.svg", svg);
    }

    private static readonly object _fileLock = new();

    private static void SaveAsset(string seedDir, string uploadsDir, string relativePath, string content)
    {
        var path1 = Path.Combine(seedDir, relativePath);
        var path2 = Path.Combine(uploadsDir, relativePath);

        lock (_fileLock)
        {
            WriteSafe(path1, content);
            WriteSafe(path2, content);
        }
    }

    private static void WriteSafe(string path, string content)
    {
        if (File.Exists(path)) return;
        try
        {
            var dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            using var fs = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.ReadWrite);
            using var writer = new StreamWriter(fs, Encoding.UTF8);
            writer.Write(content);
        }
        catch (IOException)
        {
            // Concurrent process or thread already created the file
        }
    }
}

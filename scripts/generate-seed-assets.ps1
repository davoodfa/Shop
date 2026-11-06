# Generate Seed Assets for TazehChin Persian Grocery Platform
# UTF-8 encoded with high quality SVG illustrations

$ErrorActionPreference = "Stop"

$seedDir = "seed-assets"
$wwwrootDir = "src/Shop.Api/wwwroot/uploads"

# Ensure directories exist
@("categories", "brands", "banners", "products") | ForEach-Object {
    $dir1 = Join-Path $seedDir $_
    $dir2 = Join-Path $wwwrootDir $_
    if (!(Test-Path $dir1)) { New-Item -ItemType Directory -Force -Path $dir1 | Out-Null }
    if (!(Test-Path $dir2)) { New-Item -ItemType Directory -Force -Path $dir2 | Out-Null }
}

function Save-Svg {
    param($relativePath, $svgContent)
    $path1 = Join-Path $seedDir $relativePath
    $path2 = Join-Path $wwwrootDir $relativePath
    [System.IO.File]::WriteAllText($path1, $svgContent, [System.Text.Encoding]::UTF8)
    [System.IO.File]::WriteAllText($path2, $svgContent, [System.Text.Encoding]::UTF8)
}

# 1. Generate 13 Categories
$categories = @(
    @{ Slug="fresh-fruits"; Title="میوه تازه"; Icon="🍎"; Color1="#ef4444"; Color2="#b91c1c" },
    @{ Slug="fresh-vegetables"; Title="سبزیجات تازه"; Icon="🥦"; Color1="#22c55e"; Color2="#15803d" },
    @{ Slug="dairy-and-eggs"; Title="لبنیات و تخم‌مرغ"; Icon="🧀"; Color1="#3b82f6"; Color2="#1d4ed8" },
    @{ Slug="meat-and-poultry"; Title="گوشت و مرغ"; Icon="🥩"; Color1="#e11d48"; Color2="#9f1239" },
    @{ Slug="fish-and-seafood"; Title="ماهی و آبزیان"; Icon="🐟"; Color1="#06b6d4"; Color2="#0e7490" },
    @{ Slug="bread-and-bakery"; Title="نان و شیرینی"; Icon="🥐"; Color1="#f59e0b"; Color2="#b45309" },
    @{ Slug="rice-and-grains"; Title="برنج و غلات"; Icon="🌾"; Color1="#eab308"; Color2="#a16207" },
    @{ Slug="legumes-and-nuts"; Title="حبوبات و خشکبار"; Icon="🥜"; Color1="#d97706"; Color2="#78350f" },
    @{ Slug="pasta-and-canned"; Title="ماکارونی و کنسرو"; Icon="🥫"; Color1="#ea580c"; Color2="#9a3412" },
    @{ Slug="beverages"; Title="نوشیدنی‌ها"; Icon="🧃"; Color1="#0284c7"; Color2="#0369a1" },
    @{ Slug="snacks-and-sweets"; Title="تنقلات و شکلات"; Icon="🍫"; Color1="#8b5cf6"; Color2="#6d28d9" },
    @{ Slug="frozen-foods"; Title="مواد غذایی منجمد"; Icon="🧊"; Color1="#38bdf8"; Color2="#0284c7" },
    @{ Slug="detergents-and-hygiene"; Title="شوینده و بهداشت"; Icon="🧼"; Color1="#10b981"; Color2="#047857" }
)

foreach ($c in $categories) {
    $svg = @"
<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 600 400" width="100%" height="100%">
  <defs>
    <linearGradient id="grad" x1="0%" y1="0%" x2="100%" y2="100%">
      <stop offset="0%" stop-color="$($c.Color1)" />
      <stop offset="100%" stop-color="$($c.Color2)" />
    </linearGradient>
    <filter id="shadow" x="-10%" y="-10%" width="120%" height="120%">
      <feDropShadow dx="0" dy="8" stdDeviation="6" flood-opacity="0.25"/>
    </filter>
  </defs>
  <rect width="600" height="400" rx="24" fill="url(#grad)" />
  <circle cx="300" cy="180" r="100" fill="white" fill-opacity="0.15" />
  <text x="300" y="195" font-size="80" text-anchor="middle" dominant-baseline="middle" filter="url(#shadow)">$($c.Icon)</text>
  <rect x="100" y="290" width="400" height="60" rx="16" fill="white" fill-opacity="0.95" />
  <text x="300" y="328" font-family="Vazirmatn, Tahoma, sans-serif" font-size="26" font-weight="bold" fill="#1e293b" text-anchor="middle" direction="rtl">$($c.Title)</text>
</svg>
"@
    Save-Svg "categories/$($c.Slug).svg" $svg
}

# 2. Generate 10 Brands
$brands = @(
    @{ Slug="kalleh"; Name="کاله"; Color="#e11d48"; En="Kalleh Dairy" },
    @{ Slug="mihan"; Name="میهن"; Color="#2563eb"; En="Mihan Food" },
    @{ Slug="pegah"; Name="پگاه"; Color="#0284c7"; En="Pegah Dairy" },
    @{ Slug="zar-macaron"; Name="زر ماکارون"; Color="#d97706"; En="Zar Macaron" },
    @{ Slug="tabiat"; Name="طبیعت"; Color="#16a34a"; En="Tabiat Foods" },
    @{ Slug="golestan"; Name="گلستان"; Color="#dc2626"; En="Golestan Tea & Rice" },
    @{ Slug="choopan"; Name="چوپان"; Color="#059669"; En="Choopan Dairy" },
    @{ Slug="sunich"; Name="سن‌ایچ"; Color="#ea580c"; En="Sunich Juices" },
    @{ Slug="persil"; Name="پرسیل"; Color="#0284c7"; En="Persil Detergents" },
    @{ Slug="softlan"; Name="سافتلن"; Color="#7c3aed"; En="Softlan Care" }
)

foreach ($b in $brands) {
    $svg = @"
<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 400 200" width="100%" height="100%">
  <rect width="400" height="200" rx="16" fill="#f8fafc" stroke="#e2e8f0" stroke-width="2" />
  <circle cx="80" cy="100" r="45" fill="$($b.Color)" fill-opacity="0.1" />
  <circle cx="80" cy="100" r="30" fill="$($b.Color)" />
  <text x="80" y="108" font-family="Vazirmatn, Tahoma, sans-serif" font-size="22" font-weight="bold" fill="white" text-anchor="middle">★</text>
  <text x="150" y="95" font-family="Vazirmatn, Tahoma, sans-serif" font-size="30" font-weight="900" fill="#0f172a" direction="rtl">$($b.Name)</text>
  <text x="150" y="130" font-family="sans-serif" font-size="14" font-weight="500" fill="#64748b">$($b.En)</text>
</svg>
"@
    Save-Svg "brands/$($b.Slug).svg" $svg
}

# 3. Generate 4 Banners
$banners = @(
    @{ Slug="banner-hero-fresh"; Title="طراوت و تازگی مواد غذایی، درب منزل شما"; Subtitle="ارسال اکسپرس زیر ۲ ساعت در تهران با تازه‌چین"; Color1="#15803d"; Color2="#166534"; Icon="🥬" },
    @{ Slug="banner-hero-discount"; Title="جشنواره تخفیف‌های پروتئین و لبنیات"; Subtitle="تا ۳۰٪ تخفیف روی منتخب محصولات کاله، میهن و پگاه"; Color1="#1e40af"; Color2="#1e3a8a"; Icon="🥛" },
    @{ Slug="banner-mid-fruits"; Title="میوه و سبزیجات دستچین روز"; Subtitle="ضمانت ۱۰۰٪ سلامت، تازگی و بازگشت بی قید و شرط کالا"; Color1="#c2410c"; Color2="#9a3412"; Icon="🍎" },
    @{ Slug="banner-mid-pantry"; Title="خرید آسان خواربار و مایحتاج روزانه خانه"; Subtitle="بهترین قیمت برنج طارم، روغن، پاستا و شوینده‌های معتبر"; Color1="#0f766e"; Color2="#115e59"; Icon="🛒" }
)

foreach ($bn in $banners) {
    $svg = @"
<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 1200 450" width="100%" height="100%">
  <defs>
    <linearGradient id="bgrad_$($bn.Slug)" x1="0%" y1="0%" x2="100%" y2="100%">
      <stop offset="0%" stop-color="$($bn.Color1)" />
      <stop offset="100%" stop-color="$($bn.Color2)" />
    </linearGradient>
  </defs>
  <rect width="1200" height="450" rx="28" fill="url(#bgrad_$($bn.Slug))" />
  <circle cx="1050" cy="225" r="160" fill="white" fill-opacity="0.1" />
  <text x="1050" y="260" font-size="130" text-anchor="middle">$($bn.Icon)</text>
  <rect x="80" y="80" width="180" height="38" rx="19" fill="white" fill-opacity="0.2" />
  <text x="170" y="104" font-family="Vazirmatn, Tahoma, sans-serif" font-size="15" font-weight="bold" fill="white" text-anchor="middle">سوپرمارکت تازهچین</text>
  <text x="80" y="190" font-family="Vazirmatn, Tahoma, sans-serif" font-size="44" font-weight="900" fill="white" direction="rtl">$($bn.Title)</text>
  <text x="80" y="250" font-family="Vazirmatn, Tahoma, sans-serif" font-size="22" font-weight="400" fill="#f0fdf4" direction="rtl">$($bn.Subtitle)</text>
  <rect x="80" y="310" width="200" height="54" rx="16" fill="white" />
  <text x="180" y="344" font-family="Vazirmatn, Tahoma, sans-serif" font-size="18" font-weight="bold" fill="$($bn.Color1)" text-anchor="middle">مشاهده محصولات</text>
</svg>
"@
    Save-Svg "banners/$($bn.Slug).svg" $svg
}

Write-Host "Categories, Brands, and Banners generated successfully."

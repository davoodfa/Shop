# معماری سامانه فروشگاه اینترنتی مواد غذایی «تازهچین»
## Solution Architecture Overview

این سند ساختار کلان معماری پلتفرم فروشگاه اینترنتی آنلاین سوپرمارکت و مواد غذایی (Single-Vendor Grocery E-Commerce Platform) با تمرکز بر نیازمندی‌های زبان فارسی و بازار ایران را تشریح می‌کند.

---

### ۱. اهداف کلیدی سامانه (System Objectives)
- **فروشگاه آنلاین مواد غذایی تازه و تندمصرف (FMCG Grocery Store):** تمرکز بر کالاهای سوپرمارکتی، لبنیات، میوه و سبزیجات، خواربار، گوشت و پروتئین و شوینده با مشخصات متناسب (واحدهای سنجش کیلوگرم، لیتر، بسته و ...).
- **منبع واحد حقیقت (Single Source of Truth):** بک‌اند کلیه قوانین تجاری از جمله قیمت‌گذاری، تخفیف، مالیات، موجودی انبار، هزینه‌های ارسال و وضعیت سفارشات را به شکل متمرکز کنترل و اعتبارسنجی می‌کند.
- **طراحی فارسی‌محور (Persian-First & RTL):** کلیه متون، اعداد، تاریخ‌ها (جلالی در نمایش)، راست‌چین‌سازی ساختاری با Logical Properties و نرمال‌سازی حروف فارسی (`ک/ك`، `ی/ي`، نیم‌فاصله).
- **بوت‌استرپ خودکار فروشگاه دمو (First-Run Demo Bootstrap):** راه‌اندازی اولیه پایگاه داده با بارگذاری ۱۰۰ محصول واقعی سوپرمارکتی در ۱۳ دسته‌بندی با تصاویر محلی، قیمت‌ها، موجودی انبار، بنرها و منوها بدون نیاز به داده‌ورزی دستی اولیه.

---

### ۲. الگوی معماری: مونولیت ماژولار (Modular Monolith)
به منظور تضمین سازگاری تراکنشی (Transactional Consistency) در فرآیندهای حیاتی نظیر رزرو موجودی هنگام ثبت سفارش، جلوگیری از Over-selling و ساده‌سازی عملیات استقرار و نگهداری، سامانه به عنوان یک **Modular Monolith** مبتنی بر اصول **Domain-Driven Design (DDD)** و **Clean Architecture** طراحی شده است.

```mermaid
graph TD
    ClientStorefront["Storefront (Nuxt 4 / SSR)"] -->|REST / JSON| ApiLayer["ASP.NET Core Web API (Shop.Api)"]
    ClientAdmin["Admin Panel (Vue 3 / Vuetify)"] -->|REST / JSON| ApiLayer

    subgraph Backend_Modular_Monolith ["Backend Modular Monolith (.NET 10)"]
        ApiLayer --> AppLayer["Application Layer (Shop.Application)"]
        AppLayer --> DomainLayer["Domain Layer (Shop.Domain)"]
        InfraLayer["Infrastructure Layer (Shop.Infrastructure)"] -.->|Implements Interfaces| AppLayer
        InfraLayer --> DomainLayer
    end

    subgraph Data_Storage ["Data & Storage"]
        InfraLayer --> SqlServer[("SQL Server (ShopDb)")]
        InfraLayer --> LocalStorage[("Local / S3 Storage (Assets)")]
        InfraLayer --> HangfireJobs["Hangfire (Background Tasks)"]
    end
```

---

### ۳. لایه‌بندی پروژه و مسئولیت‌ها

#### ۱. لایه دامنه (`Shop.Domain`)
- مستقل از هرگونه فریمورک یا دیتابیس (Pure C# / .NET 10).
- شامل موجودیت‌ها (`Entity<T>`)، ریشه‌های تجمیع (`AggregateRoot<T>`)، Value Objectها، رخدادهای دامنه (`DomainEvent`) و رفتارهای تغییر وضعیت اعتبارسنجی‌شده.
- ماژول‌های موجودیت:
  - `Identity`: کاربران، نقش‌ها، دسترسی‌ها، توکن‌های رفرش.
  - `Catalog`: دسته‌بندی‌ها، برندها، محصولات، تنوع‌ها (Variants)، ویژگی‌ها (Attributes)، تصاویر، مشخصات فنی.
  - `Pricing`: قوانین قیمت، قوانین مالیاتی، تخفیفات پلکانی.
  - `Inventory`: انبارها، اقلام موجودی، سوابق ورود/خروج (Stock Ledger)، رزرو موقت موجودی (Stock Reservation).
  - `Cart`: سبد خرید مهمان و کاربر لاگین‌شده، اقلام سبد.
  - `Orders`: سفارشات، اقلام، اسنپ‌شات تغییرناپذیر قیمت و آدرس، تاریخچه وضعیت.
  - `Payments`: تراکنش‌ها، پرداخت‌ها، لاگ‌های تلاش پرداخت و وضعیت شاپرکی.
  - `Shipping`: روش‌های ارسال، نواحی ارسال (Zones)، نرخ‌ها، بسته‌ها و مرسولات (Shipments)، کد رهگیری.
  - `Promotions`: کوپن‌ها، کمپین‌ها، محدودیت‌های استفاده بر اساس سقف خرید و کاربر.
  - `Cms`: صفحات ایستا، بنرهای هیرو و کمپین، منوهای داینامیک، بخش‌های صفحه اصلی.
  - `Seo`: متادیتا، قالب‌های خودکار سئو، ثبت ریدایرکت‌های ۳۰۱/۳۰۲، نقشه سایت (Sitemap).
  - `Reviews`: نظرات کاربران، امتیازدهی، تأیید توسط ادمین، برچسب خرید تأییدشده (Verified Purchase).
  - `Notifications`: الگوهای پیام، تاریخچه اعلان‌ها (SMS/Email).

#### ۲. لایه کاربرد (`Shop.Application`)
- پیاده‌سازی Use Caseها، Commandها، Queryها و DTOهای تبادل داده.
- اعتبارسنجی ورودی‌ها با FluentValidation.
- تعریف اینترفیس‌های ارائه‌دهندگان زیرساخت (`IFileStorageService`, `IPasswordHasherService`, `ITokenService`, `IPaymentProviderFactory`).

#### ۳. لایه زیرساخت (`Shop.Infrastructure`)
- نگاشت‌های EF Core و دسترسی به SQL Server با `ShopDbContext`.
- سرویس ذخیره‌سازی فایل محلی (`LocalStorageService`) و آماده‌سازی برای S3/MinIO.
- مدیریت صف‌ها و وظایف پس‌زمینه (Hangfire و این‌مموری کانال برای خروجی گزارشات).
- اجرای امن تراکنش‌های مالی و درگاه پرداخت شبیه‌سازی‌شده (`FakePaymentProvider`).

#### ۴. لایه وب API (`Shop.Api`)
- کنترلرهای تفکیک‌شده به دو فضای نام `Storefront` و `Admin`.
- مستندسازی API با OpenAPI و رابط تعاملی Scalar.
- میدل‌ویرهای امنیتی، مهار خطای یکپارچه (Global Exception Handler)، احراز هویت JWT و ثبت لاگ ساختاریافته Serilog.

---

### ۴. ماتریس تکنولوژی‌ها و نسخه‌ها

| جزء | تکنولوژی انتخابی | نسخه | توجیه فنی |
| :--- | :--- | :--- | :--- |
| بک‌اند فریمورک | ASP.NET Core | `net10.0` | عملکرد بالا، پردازش غیرهمزمان بومی، حداقل مصرف حافظه |
| ORM | Entity Framework Core | `10.0.1` | نگاشت تمیز دامنه، مایگریشن‌های پیشرفته، پشتیبانی از ایندکس و تراکنش |
| پایگاه داده | Microsoft SQL Server | `2022 / LocalDB` | پایداری، پشتیبانی تراکنش‌های ACID، کنترل همزمانی Snapshot Isolation |
| احراز هویت | JWT + Refresh Token | `BCrypt 4.0.3` | امنیت بالا، نشست‌های بدون حالت، امکان ابطال توکن |
| مستندسازی API | OpenAPI + Scalar | `Scalar 2.0.18` | رابط مدرن و سریع‌تر از سواگر، تست مستقیم اندپوینت‌ها |
| بک‌گراند جابز | Hangfire | `1.8.18` | وظایف پس‌زمینه پایدار، گزارش‌گیری، اعلان‌ها و ابطال سبدهای منقضی |
| فرانت‌استور (کاربر) | Nuxt 4 (Vue 3) | `Nuxt 3.15.4 / V4 Mode` | SSR واقعی برای سئو، هیدریشن سریع، تایپ‌اسکریپت و بهینه‌سازی تصاویر |
| پنل مدیریت (ادمین) | Vue 3 + Vuetify 3 | `Vuetify 3.7.11` | کامپوننت‌های فرم و جدول استاندارد، پشتیبانی توکار از RTL |
| تست خودکار | xUnit + FluentAssertions | `xUnit 2.9.2` | تست‌های واحد دقیق و تست‌های یکپارچه با `WebApplicationFactory` |

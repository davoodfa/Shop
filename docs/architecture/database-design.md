# طراحی پایگاه داده فروشگاه مواد غذایی «تازهچین»
## Database Architecture & Schema Design

این سند ساختار فیزیکی، جداول، ایندکس‌ها، قواعد جامعیت داده، کنترل همزمانی و استراتژی مایگریشن پایگاه داده پلتفرم «تازهچین» را تشریح می‌کند.

---

### ۱. انتخاب پایگاه داده و تنظیمات عمومی
- **موتور پایگاه داده:** Microsoft SQL Server (سازگار با نسخه 2022 و LocalDB).
- **نام پایگاه داده:** `ShopDb`.
- **سطح ایزولاسیون تراکنش‌ها:** `READ_COMMITTED_SNAPSHOT ON` به منظور جلوگیری از قفل شدن رکوردهای خواندنی (Dirty Reads / Blocking) حین ثبت همزمان سفارشات.
- **انبارش زمانی:** کلیه زمان‌ها به صورت `DATETIME2` در قالب جهانی ساعت گرینویچ (`UTC`) ذخیره می‌شوند و در لایه کلاینت به تاریخ هجری شمسی (Jalali) تبدیل می‌گردند.
- **محاسبات مالی و مقادیر پولی:** تمامی قیمت‌ها، تخفیف‌ها، مالیات‌ها و مبالغ پرداختی با دقت صریح `decimal(18,2)` نگهداری می‌شوند. استفاده از انواع ممیز شناور (float/double) در محاسبات مالی اکیداً ممنوع است.

---

### ۲. کاتالوگ ۵۵ جدول موجود در دیتابیس

| حوزه ماژول | جداول | شرح کارکرد |
| :--- | :--- | :--- |
| **هویت (Identity)** | `Users`, `Roles`, `RolePermissions`, `UserRoles`, `RefreshTokens` | مدیریت کاربران، مدیران، نقش‌ها و کنترل دسترسی بر پایه Claimها |
| **کاتالوگ (Catalog)** | `Categories`, `Brands`, `Products`, `ProductVariants`, `ProductAttributes`, `AttributeValues`, `ProductImages`, `ProductSpecifications`, `ProductCategories`, `ProductVariantAttributeValues` | درخت دسته‌بندی مواد غذایی، برندها، مشخصات فنی، تنوع‌های وزنی/حجمی کالاها و تصاویر |
| **قیمت‌گذاری (Pricing)** | `PriceRules`, `TaxRules` | قوانین مالیات ارزش افزوده و تخفیف‌های زمان‌بندی‌شده |
| **انبار و موجودی (Inventory)** | `Warehouses`, `StockItems`, `StockReservations`, `StockLedgerEntries`, `StockMovements` | انبارها، رهگیری موجودی فیزیکی و رزرو شده، پیشگیری از Overselling |
| **سبد خرید (Cart)** | `Carts`, `CartItems` | سبدهای خرید مهمان (بر اساس کوکی مهمان) و سبد ادغام‌شونده کاربران |
| **سفارشات (Orders)** | `Orders`, `OrderItems`, `OrderStatusHistories`, `OrderNotes` | چرخه حیات سفارش با اسنپ‌شات تغییرناپذیر قیمت و اطلاعات تحویل |
| **پرداخت‌ها (Payments)** | `Payments`, `PaymentAttempts`, `PaymentTransactions` | ثبت مبالغ، درگاه پرداخت، سوابق تراکنش شاپرکی و کدهای پیگیری |
| **حمل و نقل (Shipping)** | `ShippingMethods`, `ShippingZones`, `ShippingRates`, `Shipments`, `ShipmentItems` | روش‌های ارسال پیک اختصاصی، اسنپ‌باکس و پست، نرخ‌های مناطق و مرسولات پستی با کد رهگیری |
| **تخفیفات (Promotions)** | `Coupons`, `CouponUsages`, `CouponProducts`, `CouponCategories`, `PromotionCampaigns` | کدهای تخفیف درصدی و ریالی، سقف مجاز خرید، محدودیت بر اساس کاربر |
| **مدیریت محتوا (CMS)** | `CmsPages`, `Banners`, `Menus`, `MenuItems`, `HomeSections`, `LandingPages` | بنرهای تبلیغاتی، منوهای داینامیک، صفحات راهنما و ساختار صفحه نخست سوپرمارکت |
| **سئو (SEO)** | `UrlRedirects`, `SeoTemplates`, `SitemapEntries`, `SeoMetadata` | ریدایرکت‌های ۳۰۱، الگوهای متاتگ داینامیک و ثبت آدرس‌های نقشه سایت |
| **نظرات (Reviews)** | `ProductReviews` | دیدگاه‌های کاربران با برچسب خرید تأییدشده و امتیاز کیفی |
| **اعلان‌ها (Notifications)** | `NotificationTemplates`, `NotificationLogs` | قالب‌های پیامکی و ایمیلی، سوابق پیام‌های ارسال‌شده |

---

### ۳. استراتژی ایندکس‌گذاری و کارایی جستجو
1. **ایندکس‌های یکتایی (Unique Indexes):**
   - `IX_Products_Slug`: یکتایی آدرس‌های سئو فرندلی کالاها.
   - `IX_ProductVariants_Sku`: یکتایی شناسه کالا و بارکد (SKU).
   - `IX_Categories_Slug`, `IX_Brands_Slug`.
   - `IX_Users_NormalizedEmail`: سرعت و یکتایی لاگین.
   - `IX_Coupons_Code`: یکتایی کدهای تخفیف.
2. **ایندکس‌های ترکیبی (Composite Indexes):**
   - `IX_StockItems_WarehouseId_VariantId`: بازیابی سریع موجودی کالا در انبار هدف.
   - `IX_Banners_Slot_Language_IsActive_DisplayOrder`: واکشی بدون هزینه بنرهای هوم‌پیج.
   - `IX_ProductReviews_ProductId_Status`: فیلتر سریع نظرات تأییدشده هر محصول.
   - `IX_Orders_CustomerId_CreatedAtUtc`: مشاهده سوابق سفارش مشتری در سریع‌ترین زمان.

---

### ۴. مکانیسم حذف منطقی (Soft Delete)
کلیه موجودیت‌های کلیدی که واسط `ISoftDeletable` را پیاده‌سازی کرده‌اند، در متد `OnModelCreating` کلاس `ShopDbContext` دارای Global Query Filter هستند:
```csharp
modelBuilder.Entity<T>().HasQueryFilter(e => !e.IsDeleted);
```
این امر از حذف فیزیکی تصادفی داده‌ها و نقض جامعیت ارجاعی در سوابق سفارشات و انبارداری جلوگیری می‌نماید.

---

### ۵. کنترل همزمانی در رزرو موجودی (Concurrency Control)
برای جلوگیری از فروش همزمان بیش از موجودی (Overselling) در لحظات ترافیک بالای کمپین‌ها:
- تنوع کالاها (`ProductVariant`) دارای توکن همزمانی (`RowVersion / byte[]`) هستند.
- عملیات رزرو در سطح دیتابیس در تراکنش مجزا (`TransactionScope` / `BeginTransactionAsync`) بررسی و ثبت می‌گردد و موجودی قابل سفارش (`AvailableQuantity = QuantityOnHand - ReservedQuantity`) در لایه سرویس دوباره محاسبه و کنترل می‌شود.

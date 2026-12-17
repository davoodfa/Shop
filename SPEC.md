# Shop Platform — Technical Specification / مشخصات فنی پلتفرم فروشگاه

> **Version**: 1.0.0  
> **Last Updated**: 2025-11-18  
> **Status**: Active Development  

---

## 📋 Table of Contents / فهرست مطالب

1. [Executive Summary / خلاصه اجرایی](#1-executive-summary--خلاصه-اجرایی)
2. [Architecture Overview / بررسی معماری](#2-architecture-overview--بررسی-معماری)
3. [Technology Stack / پشته تکنولوژیک](#3-technology-stack--پشته-تکنولوژیک)
4. [Project Structure / ساختار پروژه](#4-project-structure--ساختار-پروژه)
5. [Domain Modules / ماژول‌های دامنه](#5-domain-modules--ماژول‌های-دامنه)
6. [API Design / طراحی API](#6-api-design--طراحی-api)
7. [Database Design / طراحی پایگاه داده](#7-database-design--طراحی-پایگاه-داده)
8. [Security Architecture / معماری امنیت](#8-security-architecture--معماری-امنیت)
9. [Testing Strategy / استراتژی تست](#9-testing-strategy--استراتژی-تست)
10. [Frontend Architecture / معماری فرانت‌اند](#10-frontend-architecture--معماری-فرانت‌اند)
11. [Deployment & DevOps / استقرار و DevOps](#11-deployment--devops--استقرار-و-devops)
12. [Implementation Roadmap / نقشه راه پیاده‌سازی](#12-implementation-roadmap--نقشه-راه-پیاده‌سازی)
13. [Architectural Decisions / تصمیمات معماری](#13-architectural-decisions--تصمیمات-معماری)
14. [Glossary / واژه‌نامه](#14-glossary--واژه‌نامه)

---

## 1. Executive Summary / خلاصه اجرایی

### English
**Shop Platform** is a modern, production-grade e-commerce solution built as a **Modular Monolith** using .NET 10, ASP.NET Core, and Entity Framework Core 10. The platform follows **Domain-Driven Design (DDD)** and **Clean Architecture** principles to ensure maintainability, testability, and future extensibility.

The system comprises **19 business modules** covering the complete e-commerce lifecycle: Identity & Access Management, Catalog, Product Variants & Attributes, Categories, Brands, Pricing, Inventory, Cart, Checkout, Orders, Payments, Shipping, Customers, Promotions, Reviews & Ratings, CMS, SEO, Notifications, and Reporting.

**Key Characteristics:**
- **Language**: Bilingual support (Persian RTL + English LTR)
- **Architecture**: Modular Monolith with strict layer boundaries
- **API**: RESTful JSON with OpenAPI 3.1 documentation (Scalar UI)
- **Testing**: Comprehensive unit tests (xUnit, FluentAssertions, Moq) + integration tests (WebApplicationFactory)
- **Frontend**: Nuxt 4 (SSR) storefront + Vue 3 (SPA) admin panel
- **Database**: Microsoft SQL Server with EF Core Code-First migrations
- **Observability**: Serilog structured logging, health checks, Hangfire background jobs

### فارسی
**پلتفرم فروشگاه (Shop Platform)** یک راه‌حل تجارت الکترونیک مدرن، سطح تولید (production-grade) است که به صورت یک **مونولیت ماژولار (Modular Monolith)** با استفاده از **.NET 10**، **ASP.NET Core** و **Entity Framework Core 10** ساخته شده است. این پلتفرم اصول **طراحی مبتنی بر دامنه (DDD)** و **معماری تمیز (Clean Architecture)** را دنبال می‌کند تا قابلیت نگهداری، تست‌پذیری و گسترش‌پذیری آینده را تضمین کند.

سیستم شامل **۱۹ ماژول تجاری** است که کل چرخه حیات تجارت الکترونیک را پوشش می‌دهد: مدیریت هویت و دسترسی، کاتالوگ، واریانت‌ها و ویژگی‌های محصول، دسته‌بندی‌ها، برندها، قیمت‌گذاری، انبارداری، سبد خرید، Checkout، سفارش‌ها، پرداخت‌ها، ارسال، مشتریان، ترویج‌ها، نظرات و امتیازات، CMS، سئو، اعلان‌ها و گزارش‌گیری.

**ویژگی‌های کلیدی:**
- **زبان**: پشتیبانی دو زبانه (فارسی RTL + انگلیسی LTR)
- **معماری**: مونولیت ماژولار با مرزهای لایه سخت‌گیرانه
- **API**: RESTful JSON با مستندات OpenAPI 3.1 (رابط کاربری Scalar)
- **تست**: تست‌های واحد جامع (xUnit، FluentAssertions، Moq) + تست‌های یکپارچگی (WebApplicationFactory)
- **فرانت‌اند**: ناکست ۴ (SSR) برای فروشگاه + Vue 3 (SPA) برای پنل ادمین
- **پایگاه داده**: Microsoft SQL Server با مهاجرهای Code-First در EF Core
- **پایش**: لاگ‌گیری ساختاریافته Serilog، Health Checks، Jobهای پس‌زمینه Hangfire

---

## 2. Architecture Overview / بررسی معماری

### 2.1 Architectural Style: Modular Monolith / سبک معماری: مونولیت ماژولار

| Aspect / جنبه | Description / توضیح |
|---|---|
| **Pattern** | Modular Monolith with DDD & Clean Architecture |
| **Why?** | Strong transactional consistency (inventory ↔ orders), operational simplicity, future service extraction readiness |
| **Module Count** | 19 business modules + shared building blocks |
| **Inter-Module Communication** | Direct service interfaces (`ICatalogModule`, `IInventoryModule`, `IOrderModule`) + Application Events |
| **Boundary Enforcement** | NetArchTest in `Shop.ArchitectureTests` |

### 2.2 Layering & Project Structure / لایه‌بندی و ساختار پروژه

```
Shop/
├── docs/                               # Architectural & operational documentation / مستندات معماری و عملیات
├── src/
│   ├── Shop.Domain/                    # Domain Layer: Entities, VOs, Domain Events, Enums, Aggregate Roots
│   │   ├── Common/                     # Base entities, IAggregateRoot, ValueObject, IDomainEvent
│   │   └── Modules/                    # 19 Business Domain Aggregates / ۱۹ Aggregate دامنه تجاری
│   │       ├── Identity/               # Users, Roles, RefreshTokens, Permissions
│   │       ├── Catalog/                # Products, Variants, Images, Specifications
│   │       ├── Categories/             # Hierarchical categories
│   │       ├── Brands/                 # Brand registry
│   │       ├── Attributes/             # Product attributes & values
│   │       ├── Pricing/                # Price records, tiered pricing, tax rates
│   │       ├── Inventory/              # Stock items, reservations, transactions
│   │       ├── Cart/                   # Cart, CartItems
│   │       ├── Checkout/               # CheckoutSession
│   │       ├── Orders/                 # Orders, OrderItems, StatusHistory, Notes
│   │       ├── Payments/               # PaymentTransactions, Refunds
│   │       ├── Shipping/               # ShippingMethods, Zones, Shipments
│   │       ├── Customers/              # Customer profiles, Addresses
│   │       ├── Promotions/             # Coupons, DiscountRules
│   │       ├── Reviews/                # ProductReviews, Votes
│   │       ├── Cms/                    # ContentPages, Banners, FAQs
│   │       ├── Seo/                    # SeoMetadata, UrlRedirects
│   │       ├── Notifications/          # Templates, Logs
│   │       └── Reporting/              # Read-models / Reporting views
│   ├── Shop.Application/               # Application Layer: Use Cases, Commands, Queries, DTOs, Validators
│   │   ├── Common/                     # Behaviors, Interfaces (IEmailService, IStorageService), Result Pattern
│   │   └── Modules/                    # Modular application services, handlers, DTOs, contracts
│   ├── Shop.Infrastructure/            # Infrastructure Layer: EF Core, Migrations, Repositories, External Integrations
│   │   ├── Persistence/                # ShopDbContext, IEntityTypeConfiguration<T>, Interceptors
│   │   ├── Storage/                    # S3-compatible / Local disk storage provider
│   │   ├── BackgroundJobs/             # Hangfire job configurations & handlers
│   │   └── Services/                   # Email, Payment gateways, Token generation
│   ├── Shop.Api/                       # Presentation / API: ASP.NET Core Web API
│   │   ├── Controllers/                # Grouped by module & audience (Storefront vs Admin)
│   │   ├── Middlewares/                # Global exception handling, security headers, correlation ID
│   │   └── Extensions/                 # Service collection extensions per module
│   ├── storefront/                     # Nuxt 4 + Vue 3 Storefront (SSR, SEO, Pinia, Tailwind/UnoCSS)
│   └── admin/                          # Vue 3 SPA Admin Panel (Vuetify 3 / Pinia / TypeScript)
└── tests/
    ├── Shop.UnitTests/                 # Domain logic, entity invariants, business rules
    ├── Shop.IntegrationTests/          # API endpoints, DB interactions, WebApplicationFactory
    └── Shop.ArchitectureTests/         # NetArchTest: boundary separation, anti-corruption
```

### 2.3 Core Principles & Boundaries / اصول و مرزهای اصلی

| Principle / اصل | Description / توضیح |
|---|---|
| **Dependency Rule** | Domain → Application → Infrastructure → API (inward only) |
| **Module Independence** | Modules communicate via interfaces or events; no direct EF navigation across aggregates |
| **No Entity Exposure** | API returns DTOs only; domain entities never leak to presentation |
| **Async & Cancellation** | All I/O is `async` with `CancellationToken` propagation |
| **Result Pattern** | `Result<T>` / `Error` for explicit error handling (no exceptions for control flow) |
| **Idempotency** | Critical endpoints (payments, orders) are idempotent |

---

## 3. Technology Stack / پشته تکنولوژیک

### 3.1 Backend / بک‌اند

| Category / دسته | Technology / تکنولوژی | Version / نسخه | Purpose / هدف |
|---|---|---|---|
| **Runtime** | .NET | 10.0 (Preview) | Application runtime |
| **Web Framework** | ASP.NET Core | 10.0 | REST API, Controllers, Middleware |
| **ORM** | Entity Framework Core | 10.0 | Code-First DB access, migrations |
| **Database** | Microsoft SQL Server | 2022 / Azure SQL | Primary relational store |
| **Validation** | FluentValidation | 11.11 | Request/command validation |
| **Auth** | ASP.NET Core Identity + JWT | 10.0 | Authentication & Authorization |
| **Password Hashing** | BCrypt.Net-Next | 4.0.3 | Secure password hashing (cost 11) |
| **Background Jobs** | Hangfire | 1.8.18 | Recurring & fire-and-forget jobs |
| **Logging** | Serilog | 9.0 | Structured JSON logging |
| **API Docs** | Scalar.AspNetCore | 2.0.18 | OpenAPI 3.1 UI (modern Swagger alternative) |
| **Testing** | xUnit, FluentAssertions, Moq | Latest | Unit & Integration testing |
| **Architecture Tests** | NetArchTest | Latest | Enforce layer/module boundaries |

### 3.2 Frontend / فرانت‌اند

| Application / اپلیکیشن | Stack / پشته |
|---|---|
| **Storefront (Public)** | Nuxt 4 + Vue 3 (SSR), TypeScript, Pinia, Tailwind CSS / UnoCSS, RTL support |
| **Admin Panel** | Vue 3 (SPA), TypeScript, Pinia, Vue Router, Vuetify 3 (or PrimeVue/Tailwind) |

### 3.3 DevOps & Infrastructure / DevOps و زیرساخت

| Component / جزء | Technology / تکنولوژی |
|---|---|
| **Containerization** | Docker, Docker Compose |
| **Reverse Proxy** | Nginx / Caddy |
| **CI/CD** | GitHub Actions / GitLab CI (planned) |
| **Secrets Management** | Environment variables, Azure Key Vault / AWS Secrets Manager (prod) |
| **Observability** | Serilog → Seq / ELK / Loki (planned), Health Checks |

---

## 4. Project Structure / ساختار پروژه

### 4.1 Solution File / فایل Solution

```
Shop.sln
├── src/
│   ├── Shop.Domain/Shop.Domain.csproj
│   ├── Shop.Application/Shop.Application.csproj
│   ├── Shop.Infrastructure/Shop.Infrastructure.csproj
│   ├── Shop.Api/Shop.Api.csproj
│   ├── storefront/ (Nuxt project)
│   └── admin/ (Vue project)
├── tests/
│   ├── Shop.UnitTests/Shop.UnitTests.csproj
│   ├── Shop.IntegrationTests/Shop.IntegrationTests.csproj
│   └── Shop.ArchitectureTests/Shop.ArchitectureTests.csproj
└── docs/
```

### 4.2 Key Configuration Files / فایل‌های کانفیگ کلیدی

| File / فایل | Purpose / هدف |
|---|---|
| `Directory.Build.props` | Centralized package versions, analysis settings |
| `global.json` | .NET SDK version pinning |
| `.editorconfig` | Code style consistency |
| `docker-compose.yml` | Local dev environment (SQL Server, API, Frontends) |
| `Dockerfile.api` | Multi-stage .NET build |
| `Dockerfile.storefront` | Multi-stage Node/Nuxt build |
| `Dockerfile.admin` | Nginx static serve |

---

## 5. Domain Modules / ماژول‌های دامنه

> **Total**: 19 Business Modules / **مجموع**: ۱۹ ماژول تجاری

| # | Module / ماژول | Description / توضیح | Key Entities / موجودیت‌های کلیدی | Dependencies / وابستگی‌ها |
|---|---|---|---|---|
| 1 | **Identity & Access** | Auth, JWT, Refresh Tokens, RBAC, MFA foundation | `ApplicationUser`, `Role`, `UserRole`, `RefreshToken`, `Permission` | None (Foundation) |
| 2 | **Catalog** | Product master data, descriptions, SEO, status | `Product`, `ProductImage`, `ProductSpecification` | Categories, Brands, Variants |
| 3 | **Variants & Attributes** | Configurable attributes, SKU generation, variant matrix | `ProductAttribute`, `AttributeValue`, `ProductVariant`, `ProductVariantAttributeValue` | Catalog |
| 4 | **Categories** | Hierarchical trees, slugs, banners, filters | `Category`, `ProductCategory` | None (referenced by Catalog) |
| 5 | **Brands** | Brand registry, logos, SEO slugs | `Brand` | None (referenced by Catalog) |
| 6 | **Pricing** | Base/sale price, tiered pricing, scheduled changes, tax | `PriceRecord`, `TieredPrice`, `TaxRate` | Catalog, Variants |
| 7 | **Inventory** | Stock tracking, reservations, audit log, low-stock alerts | `InventoryItem`, `StockReservation`, `InventoryTransaction` | Variants, Orders |
| 8 | **Cart** | Persistent/guest cart, price snapshots, merge on login | `Cart`, `CartItem` | Variants, Pricing, Inventory |
| 9 | **Checkout** | Multi-step orchestration, stock reservation, order init | `CheckoutSession` | Cart, Customers, Shipping, Payments, Promotions, Inventory, Orders |
| 10 | **Orders** | State machine, items, history, tracking, invoices | `Order`, `OrderItem`, `OrderStatusHistory`, `OrderNote`, `OrderAddress` | Customers, Payments, Shipping, Inventory |
| 11 | **Payments** | Gateway abstraction, webhooks, refunds, audit | `PaymentTransaction`, `PaymentMethod`, `Refund` | Orders |
| 12 | **Shipping** | Methods, rate calculation, zones, shipments, tracking | `ShippingMethod`, `ShippingZone`, `Shipment`, `ShipmentPackage` | Orders |
| 13 | **Customers** | Profiles, address book, preferences, order history | `Customer`, `CustomerAddress` | Identity |
| 14 | **Promotions** | Coupons, discounts, conditions, usage limits | `Coupon`, `CouponUsage`, `PromotionRule` | Cart, Orders, Customers |
| 15 | **Reviews & Ratings** | 1-5 stars, verified purchase, moderation | `ProductReview`, `ReviewVote` | Catalog, Customers, Orders |
| 16 | **CMS** | Content pages, banners, FAQs | `ContentPage`, `Banner`, `FaqItem` | None |
| 17 | **SEO** | Sitemap, robots.txt, canonical, OpenGraph, JSON-LD | `SeoMetadata`, `UrlRedirect` | Catalog, Categories, CMS |
| 18 | **Notifications** | Email/SMS/In-app, templates, Hangfire dispatch | `NotificationTemplate`, `NotificationLog` | Hangfire |
| 19 | **Reporting** | Sales analytics, revenue, top products, exports | Read-models: `DailySalesSummary`, `ProductSalesSummary` | Orders, Inventory, Customers |

### 5.1 Module Communication Patterns / الگوهای ارتباط ماژول‌ها

```csharp
// Direct service interface (synchronous, within same transaction scope)
public interface IInventoryModule
{
    Task<Result> ReserveStockAsync(Guid variantId, int quantity, Guid cartId, CancellationToken ct);
    Task ReleaseReservationAsync(Guid reservationId, CancellationToken ct);
}

// Application Event (asynchronous, eventual consistency)
public record StockReservationCreatedDomainEvent(
    Guid ReservationId, 
    Guid VariantId, 
    int Quantity, 
    DateTime ExpiresAtUtc
) : IDomainEvent;
```

---

## 6. API Design / طراحی API

### 6.1 Principles & Protocols / اصول و پروتکل‌ها

| Aspect / جنبه | Specification / مشخصات |
|---|---|
| **Style** | RESTful JSON API |
| **OpenAPI Spec** | 3.1 with Scalar UI |
| **Base Paths** | `/api/v1/storefront/...` (public/customer), `/api/v1/admin/...` (back-office), `/api/v1/auth/...` (auth) |
| **Versioning** | URL path (`v1`) + future header-based |

### 6.2 Response Envelopes / لिफاف‌های پاسخ

#### Success Response / پاسخ موفق
```json
{
  "isSuccess": true,
  "data": { ... },
  "message": null
}
```

#### Paginated Response / پاسخ صفحه‌بندی شده
```json
{
  "items": [ ... ],
  "pageNumber": 1,
  "pageSize": 20,
  "totalCount": 154,
  "totalPages": 8,
  "hasPreviousPage": false,
  "hasNextPage": true
}
```

#### Error Response (RFC 7807 ProblemDetails) / پاسخ خطا
```json
{
  "type": "https://tools.ietf.org/html/rfc7231#section-6.5.1",
  "title": "Validation Error",
  "status": 400,
  "detail": "One or more validation failures occurred.",
  "errors": {
    "Email": ["The Email field is required.", "Invalid email format."]
  },
  "traceId": "00-9f2b845f-..."
}
```

### 6.3 Core Endpoint Groups / گروه‌های اصلی اندپوینت

| Group / گروه | Base Path / مسیر پایه | Key Endpoints / اندپوینت‌های کلیدی |
|---|---|---|
| **Authentication** | `/api/v1/auth` | `POST /register`, `POST /login`, `POST /refresh-token`, `POST /revoke-token`, `GET /me`, `POST /forgot-password`, `POST /reset-password`, `POST /verify-email`, `POST /resend-verification-email` |
| **Storefront Catalog** | `/api/v1/storefront` | `GET /categories`, `GET /brands`, `GET /products`, `GET /products/{slug}`, `GET /products/{id}/reviews` |
| **Cart & Checkout** | `/api/v1/storefront` | `GET /cart`, `POST /cart/items`, `PUT /cart/items/{id}`, `DELETE /cart/items/{id}`, `POST /cart/apply-coupon`, `POST /checkout/initialize`, `POST /checkout/submit` |
| **Customer Portal** | `/api/v1/storefront/account` | `GET /orders`, `GET /orders/{id}`, `GET /addresses`, `POST /addresses` |
| **Admin Products** | `/api/v1/admin/products` | `GET`, `POST`, `PUT`, `DELETE`, `PUT /{id}/publish`, `PUT /{id}/archive` |
| **Admin Categories** | `/api/v1/admin/categories` | `GET` (tree), `POST`, `PUT`, `DELETE` |
| **Admin Orders** | `/api/v1/admin/orders` | `GET` (filtered), `PUT /{id}/status`, `POST /{id}/shipments` |
| **Admin Inventory** | `/api/v1/admin/inventory` | `GET`, `POST /adjust` |
| **Admin Promotions** | `/api/v1/admin/coupons` | `GET`, `POST`, `PUT`, `DELETE` |
| **Admin Reviews** | `/api/v1/admin/reviews` | `GET /pending`, `PUT /{id}/status` |
| **Admin Reports** | `/api/v1/admin/reports` | `GET /sales-summary`, `GET /top-products`, `GET /low-stock` |

### 6.4 Authentication & Authorization / احراز هویت و مجوز

| Mechanism / مکانیزم | Details / جزئیات |
|---|---|
| **Access Token** | JWT (HS256/RS256), 15-30 min expiry, in-memory or HttpOnly cookie |
| **Refresh Token** | 64-byte cryptographically random, rotation on use, IP/User-Agent binding |
| **RBAC Roles** | `SuperAdmin`, `StoreManager`, `CatalogManager`, `OrderManager`, `Customer` |
| **Permissions** | Granular: `products:write`, `orders:cancel`, `finance:export`, etc. |
| **Policy Enforcement** | `[Authorize(Policy = Permissions.Products.Edit)]` |

---

## 7. Database Design / طراحی پایگاه داده

### 7.1 Engine & Strategy / موتور و استراتژی

| Property / ویژگی | Value / مقدار |
|---|---|
| **RDBMS** | Microsoft SQL Server (Standard / Developer / Azure SQL / Linux Container) |
| **ORM** | Entity Framework Core 10 |
| **Approach** | Code-First with Fluent API (`IEntityTypeConfiguration<T>`) |
| **Migrations** | In `Shop.Infrastructure/Persistence/Migrations` |
| **No Data Annotations** | Domain entities are pure; config in Infrastructure |

### 7.2 Global Conventions / قراردادهای سراسری

| Convention / قرارداد | Specification / مشخصات |
|---|---|
| **Table Names** | PascalCase, pluralized (`Products`, `OrderItems`) |
| **Primary Keys** | `Id` (GUID `uniqueidentifier` sequential or `bigint` identity) |
| **Foreign Keys** | `{EntityName}Id` (e.g., `CustomerId`, `OrderId`) |
| **Indexes** | `IX_{TableName}_{ColumnName(s)}` |
| **Unique Constraints** | `UX_{TableName}_{ColumnName(s)}` |
| **Audit Fields** | `CreatedAtUtc`, `CreatedBy`, `LastModifiedAtUtc`, `LastModifiedBy` (via `IAuditableEntity`) |
| **Soft Delete** | `IsDeleted`, `DeletedAtUtc`, `DeletedBy` (via `ISoftDeletable` + Global Query Filter) |
| **Concurrency** | `byte[] RowVersion` on high-contention entities (`ProductVariant`, `InventoryItem`, `Order`) |
| **Monetary** | `decimal(18,2)` or `decimal(18,4)` — never `float`/`double` |
| **Strings** | Length-constrained `nvarchar(x)`; `nvarchar(max)` only for rich text |
| **Dates** | UTC `datetime2` |

### 7.3 Core Schema Overview / نمای کلی اسکیمای اصلی

#### Identity Schema
```sql
Users:          Id, Email, NormalizedEmail, PasswordHash, FirstName, LastName, 
                PhoneNumber, IsActive, EmailConfirmed, SecurityStamp, CreatedAtUtc
Roles:          Id, Name, NormalizedName, Description
UserRoles:      UserId, RoleId
RefreshTokens:  Id, UserId, Token, ExpiresAtUtc, IsRevoked, ReplacedByToken, CreatedAtUtc
Permissions:    Id, Code, Description, Module
RolePermissions: RoleId, PermissionId
```

#### Catalog, Categories & Attributes
```sql
Categories:             Id, ParentCategoryId, Name, Slug (UX), Description, ImageUrl, DisplayOrder, IsActive
Brands:                 Id, Name, Slug (UX), LogoUrl, Description, WebsiteUrl, IsActive
Products:               Id, BrandId, Name, Slug (UX), ShortDescription, FullDescription, 
                        Status (Draft/Published/Archived), BasePrice, IsFeatured, CreatedAtUtc
ProductCategories:      ProductId, CategoryId, IsPrimary
ProductAttributes:      Id, Name, DisplayName
AttributeValues:        Id, AttributeId, Value, DisplayOrder
ProductVariants:        Id, ProductId, Sku (UX), Gtin, Price, CompareAtPrice, WeightKg, IsActive, RowVersion
ProductVariantAttrVals: ProductVariantId, AttributeValueId
ProductImages:          Id, ProductId, Url, AltText, DisplayOrder, IsMain
```

#### Inventory
```sql
InventoryItems:     Id, ProductVariantId (UX), StockOnHand, StockReserved, LowStockThreshold, RowVersion
StockReservations:  Id, ProductVariantId, CartOrSessionId, Quantity, ExpiresAtUtc, Status
InventoryTransactions: Id, InventoryItemId, QuantityChange, TransactionType, ReferenceId, CreatedAtUtc
```

#### Cart & Checkout
```sql
Carts:      Id, CustomerId, GuestSessionId, CreatedAtUtc, LastActivityUtc
CartItems:  Id, CartId, ProductVariantId, Quantity, UnitPriceSnapshot, CreatedAtUtc
```

#### Orders & Shipping
```sql
Orders:              Id, OrderNumber (UX), CustomerId, Status, Currency, 
                     Subtotal, ShippingCost, DiscountAmount, TaxAmount, GrandTotal,
                     ShippingAddressSnapshot, BillingAddressSnapshot, CreatedAtUtc, RowVersion
OrderItems:          Id, OrderId, ProductVariantId, ProductName, VariantName, Sku, UnitPrice, Quantity, TotalPrice
OrderStatusHistories:Id, OrderId, OldStatus, NewStatus, ChangedBy, Note, CreatedAtUtc
Shipments:           Id, OrderId, ShippingMethodId, TrackingNumber, Carrier, ShippedAtUtc, DeliveredAtUtc
```

#### Payments
```sql
PaymentTransactions: Id, OrderId, PaymentMethod, TransactionReference, Amount, Currency, Status, RawGatewayResponse, CreatedAtUtc
```

#### Promotions, Reviews & Content
```sql
Coupons:           Id, Code (UX), DiscountType, DiscountValue, MinOrderAmount, MaxDiscountAmount,
                   StartDateUtc, EndDateUtc, UsageLimit, TimesUsed, IsActive
ProductReviews:    Id, ProductId, CustomerId, Rating (1-5), Title, Comment, 
                   Status (Pending/Approved/Rejected), IsVerifiedPurchase, CreatedAtUtc
ContentPages:      Id, Title, Slug (UX), HtmlContent, IsPublished, MetaTitle, MetaDescription
Banners:           Id, Title, ImageUrl, TargetUrl, Position, DisplayOrder, IsActive
```

---

## 8. Security Architecture / معماری امنیت

### 8.1 Authentication & Token Management / احراز هویت و مدیریت توکن

| Component / جزء | Specification / مشخصات |
|---|---|
| **JWT Algorithm** | HMAC-SHA256 (HS256) or RSA256 with ≥256-bit key |
| **Access Token Lifetime** | 15-30 minutes |
| **Token Storage** | Memory or HttpOnly Secure cookies (SameSite=Strict) |
| **Refresh Token** | 64-byte cryptographically random, hashed in DB |
| **Refresh Token Rotation** | Mandatory on every use; theft detection via reuse revocation |
| **Password Hashing** | BCrypt (cost 11) via `BCrypt.Net-Next` |
| **MFA Foundation** | TOTP infrastructure ready (Phase 9+) |

### 8.2 Authorization & Access Control / مجوز و کنترل دسترسی

| Mechanism / مکانیزم | Details / جزئیات |
|---|---|
| **RBAC Roles** | `SuperAdmin`, `StoreManager`, `CatalogManager`, `OrderManager`, `Customer` |
| **Permission Policies** | Granular permissions (e.g., `products:write`, `orders:cancel`, `finance:export`) |
| **Policy Enforcement** | `[Authorize(Policy = Permissions.Products.Edit)]` on controllers/actions |
| **Resource-Based** | Ownership checks for customer-scoped resources (orders, addresses) |

### 8.3 Threat Mitigation / کاهش تهدیدها

| Threat / تهدید | Mitigation / کاهش |
|---|---|
| **SQL Injection** | 100% parameterized EF Core LINQ; raw SQL audited & parameterized |
| **XSS** | Auto HTML encoding in Nuxt/Vue; backend sanitization (Ganss.Xss) for rich text; CSP headers |
| **CSRF** | Stateless Bearer auth for API; SameSite cookies if cookie sessions used |
| **Rate Limiting** | ASP.NET Core RateLimiter on `/login`, `/register`, `/forgot-password`, `/checkout` |
| **Input Validation** | FluentValidation on all commands/request DTOs |
| **Secrets** | Environment variables / `appsettings.*.json` (gitignored); Azure Key Vault / AWS Secrets Manager in prod |
| **PCI Compliance** | Credit card data never touches app DB; delegated to tokenized gateway / iframes |

---

## 9. Testing Strategy / استراتژی تست

### 9.1 Test Pyramid / هرم تست

```
                    ┌─────────────────┐
                    │  E2E / Contract │  ← Few, critical user journeys
                    │   (Planned)     │
            ┌───────┴───────┬─────────┴───────┐
            │               │                 │
    ┌───────┴───────┐ ┌────┴────┐     ┌───────┴───────┐
    │  Integration  │ │Contract │     │   Architecture  │
    │   Tests       │ │ Tests   │     │    Tests        │
    │ (WebAppFactory)│ │(Planned)│     │  (NetArchTest)  │
    └───────┬───────┘ └────┬────┘     └───────┬───────┘
            │              │                 │
    ┌───────┴──────────────┴─────────────────┴───────┐
    │              Unit Tests (xUnit)                  │
    │  Domain Invariants • Business Rules • Validators │
    └──────────────────────────────────────────────────┘
```

### 9.2 Unit Tests / تست‌های واحد (`Shop.UnitTests`)

| Focus / تمرکز | Coverage Target / هدف پوشش | Tools / ابزارها |
|---|---|---|
| **Domain Invariants** | 100% of aggregate root logic | xUnit, FluentAssertions |
| **Entity Behavior** | All public methods + edge cases | xUnit, FluentAssertions |
| **Value Objects** | Equality, validation, factories | xUnit, FluentAssertions |
| **Domain Services** | Pure business logic (no I/O) | xUnit, Moq (for deps) |
| **Validators** | All FluentValidation rules | xUnit, FluentValidation.TestHelper |
| **Application Handlers** | Command/Query orchestration | xUnit, Moq |

**Example Test Structure:**
```csharp
// tests/Shop.UnitTests/Identity/UserDomainTests.cs
public class UserDomainTests
{
    [Fact]
    public void RecordFailedLogin_ShouldLockAccount_AfterThresholdReached()
    {
        var user = User.Create("test@example.com", "hash", "Test", "User");
        var now = DateTime.UtcNow;

        // 4 failed attempts → not locked
        for (int i = 0; i < 4; i++)
        {
            user.RecordFailedLogin(now, maxFailedAttempts: 5, lockoutMinutes: 15);
            user.IsLockedOut(now).Should().BeFalse();
        }

        // 5th attempt → locked
        user.RecordFailedLogin(now, maxFailedAttempts: 5, lockoutMinutes: 15);
        user.IsLockedOut(now).Should().BeTrue();
        user.LockoutEndUtc.Should().Be(now.AddMinutes(15));

        // After lockout expiry → not locked
        user.IsLockedOut(now.AddMinutes(16)).Should().BeFalse();

        // Unlock resets
        user.Unlock();
        user.IsLockedOut(now).Should().BeFalse();
        user.AccessFailedCount.Should().Be(0);
    }
}
```

### 9.3 Integration Tests / تست‌های یکپارچگی (`Shop.IntegrationTests`)

| Focus / تمرکز | Coverage Target / هدف پوشش | Tools / ابزارها |
|---|---|---|
| **API Endpoints** | All public/admin endpoints | xUnit, WebApplicationFactory, FluentAssertions |
| **Auth Flows** | Register, login, refresh, logout, lockout, password reset, email verification | xUnit, HttpClient |
| **Database** | EF Core migrations, query filters, concurrency | InMemory / TestContainers (SQL Server) |
| **Module Interactions** | Cart→Checkout→Order, Inventory reservations, Payment flows | xUnit, WebApplicationFactory |
| **Concurrency** | Race conditions on stock reservation, order placement | xUnit, parallel execution |
| **Background Jobs** | Hangfire job enqueue/execution | xUnit, Hangfire test harness |

**Example Integration Test:**
```csharp
// tests/Shop.IntegrationTests/Controllers/AuthEndpointsTests.cs
public class AuthEndpointsTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public AuthEndpointsTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Register_WithValidData_ShouldReturn200AndAuthTokens()
    {
        var email = $"user_{Guid.NewGuid():N}@example.com";
        var request = new RegisterRequestDto(
            Email: email,
            Password: "SecurePassword123!",
            FirstName: "Ali",
            LastName: "Rezaei",
            PhoneNumber: "09121112233");

        var response = await _client.PostAsJsonAsync("/api/v1/auth/register", request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<ApiResponse<AuthResponseDto>>();
        result.Should().NotBeNull();
        result!.IsSuccess.Should().BeTrue();
        result.Data!.AccessToken.Should().NotBeNullOrWhiteSpace();
        result.Data.RefreshToken.Should().NotBeNullOrWhiteSpace();
        result.Data.User.Email.Should().Be(email);
        result.Data.User.Roles.Should().Contain("Customer");
    }
}
```

### 9.4 Architecture Tests / تست‌های معماری (`Shop.ArchitectureTests`)

```csharp
// Enforces: Domain has no external deps; Application only depends on Domain; etc.
[Fact]
public void Domain_ShouldNot_HaveDependencyOnInfrastructure()
{
    var result = Types.InAssembly(DomainAssembly)
        .ShouldNot()
        .HaveDependencyOn("Shop.Infrastructure")
        .GetResult();
    result.IsSuccessful.Should().BeTrue();
}
```

### 9.5 Test Execution / اجرای تست

```bash
# Run all tests with coverage
dotnet test --collect:"XPlat Code Coverage" --results-directory ./TestResults

# Run only unit tests
dotnet test tests/Shop.UnitTests/Shop.UnitTests.csproj

# Run only integration tests
dotnet test tests/Shop.IntegrationTests/Shop.IntegrationTests.csproj

# Run architecture tests
dotnet test tests/Shop.ArchitectureTests/Shop.ArchitectureTests.csproj

# Generate coverage report (requires reportgenerator)
dotnet tool install -g dotnet-reportgenerator-globaltool
reportgenerator -reports:"./TestResults/**/coverage.cobertura.xml" -targetdir:"./CoverageReport" -reporttypes:Html
```

### 9.6 Bilingual Test Considerations / ملاحظات تست دو زبانه

| Aspect / جنبه | Implementation / پیاده‌سازی |
|---|---|
| **Persian Text Normalization** | Dedicated tests for `PersianTextNormalizer` (Y/Arabic digits, half-spaces, ZWNJ) |
| **RTL Validation** | UI snapshot tests for RTL layouts (planned with Playwright) |
| **Localization** | Resource file tests for Persian/English validation messages |
| **Date/Calendar** | Tests for Persian calendar conversions (Shamsi ↔ Gregorian) |

---

## 10. Frontend Architecture / معماری فرانت‌اند

### 10.1 Storefront (Public) / فروشگاه (عمومی)

| Aspect / جنبه | Technology / تکنولوژی |
|---|---|
| **Framework** | Nuxt 4 (Vue 3) — SSR + Hybrid Rendering |
| **Language** | TypeScript (strict mode) |
| **State Management** | Pinia (`useCartStore`, `useAuthStore`, `useCatalogStore`) |
| **Styling** | Tailwind CSS / UnoCSS — Mobile-first, RTL support for Persian/Arabic |
| **SEO** | Full SSR for PDP, PLP, CMS pages; Dynamic meta, OpenGraph, JSON-LD (Product, BreadcrumbList, Organization) |
| **Images** | `<NuxtImg>` with responsive breakpoints, WebP/AVIF |
| **Performance** | Route prefetching, client-side transitions, lazy hydration |

### 10.2 Admin Panel (Back Office) / پنل ادمین (دفتر خلفی)

| Aspect / جنبه | Technology / تکنولوژی |
|---|---|
| **Framework** | Vue 3 SPA |
| **Language** | TypeScript |
| **Component Library** | Vuetify 3 (or PrimeVue/Tailwind) — Data tables, date pickers, dialogs, charts |
| **State** | Pinia + Vue Router (guards for role-based access) |
| **Key Modules** | Dashboard, Catalog Management (multi-tab), Orders, Inventory, Promotions, Customers, CMS, Settings |

### 10.3 API Integration / یکپارچگی API

| Approach / رویکرد | Details / جزئیات |
|---|---|
| **Type-Safe Client** | Generated from OpenAPI spec (Orval / openapi-typescript) |
| **Composable Wrapper** | `useApi` with centralized error handling |
| **Error Interceptor** | 401 → Auto refresh token; 403 → Forbidden UI; 422/400 → Field errors; 500 → Toast + logging |

---

## 11. Deployment & DevOps / استقرار و DevOps

### 11.1 Hosting Architecture / معماری میزبانی

| Component / جزء | Options / گزینه‌ها |
|---|---|
| **Backend API** | Kestrel + Nginx/Caddy reverse proxy, or Docker container, or IIS |
| **Background Jobs** | Hangfire in-process (API) or separate worker container (SQL Server storage) |
| **Database** | SQL Server 2022 (Container / Azure SQL / Managed Instance) |
| **Storefront** | Node.js Nitro server (Nuxt SSR) or Docker |
| **Admin Panel** | Static SPA on Nginx / CDN or served via API reverse proxy |

### 11.2 Docker Compose (Local Dev)

```yaml
# docker-compose.yml
services:
  sqlserver:
    image: mcr.microsoft.com/mssql/server:2022-latest
    environment:
      - ACCEPT_EULA=Y
      - SA_PASSWORD=YourStrong@Passw0rd
    ports: ["1433:1433"]
    volumes: [sqlserver_data:/var/opt/mssql]

  backend-api:
    build: 
      context: .
      dockerfile: src/Shop.Api/Dockerfile
    ports: ["5000:8080"]
    environment:
      - ConnectionStrings__Default=Server=sqlserver;Database=ShopDb;User=sa;Password=YourStrong@Passw0rd;TrustServerCertificate=True
      - ASPNETCORE_ENVIRONMENT=Development
    depends_on: [sqlserver]

  storefront:
    build:
      context: ./src/storefront
      dockerfile: Dockerfile
    ports: ["3000:3000"]
    environment:
      - NUXT_PUBLIC_API_BASE=http://backend-api:8080/api/v1

  admin:
    build:
      context: ./src/admin
      dockerfile: Dockerfile
    ports: ["8081:80"]
    depends_on: [backend-api]

volumes:
  sqlserver_data:
```

### 11.3 Health Checks & Observability / Health Checks و پایش

| Endpoint / اندپوین트 | Purpose / هدف |
|---|---|
| `GET /health/live` | Liveness probe — process is healthy |
| `GET /health/ready` | Readiness probe — SQL connectivity + dependencies |
| **Logging** | Serilog → JSON → Console / Files / Seq / ELK / Loki |
| **Metrics** | Prometheus scrape endpoint (planned) |
| **Tracing** | OpenTelemetry / W3C TraceContext (correlation ID middleware) |

---

## 12. Implementation Roadmap / نقشه راه پیاده‌سازی

| Phase / فاز | Title / عنوان | Key Deliverables / تحویل‌های کلیدی | Status / وضعیت |
|---|---|---|---|
| **0** | Project Setup & Docs | Git, .gitignore, solution structure, core docs | ✅ Done |
| **1** | Core Domain & Building Blocks | `Entity<TId>`, `AggregateRoot`, `ValueObject`, `Result<T>`, `Error`, `IUnitOfWork`, `IRepository<T>` | ✅ Done |
| **2** | Database Infrastructure | EF Core + SQL Server, `ShopDbContext`, modular configs, soft-delete interceptor, concurrency tokens, baseline migration | ✅ Done |
| **3** | Identity & Access Management | User/Role entities, JWT + Refresh tokens, RBAC policies, auth endpoints, unit/integration tests | ✅ Done |
| **4** | Catalog, Categories, Brands, Attributes | Entities, CRUD services, slug generation, category trees, variant matrix, storefront/admin endpoints, tests | ✅ Done |
| **5** | Pricing & Inventory | Price records, tiered pricing, tax, stock tracking, reservations (RowVersion), expiration cleanup, concurrency tests | ✅ Done |
| **6** | Cart & Checkout | Guest/customer cart, stock validation, price recalculation, checkout workflow, order creation transaction | 🔄 In Progress |
| **7** | Orders, Shipping, Payments | Order state machine, payment gateway abstraction, webhooks, shipping rates, shipments, customer/admin endpoints | ⏳ Planned |
| **8** | Customers, Promotions, Reviews | Address book, coupons/discount engine, reviews + moderation | ⏳ Planned |
| **9** | CMS, SEO, Notifications, Reporting | Content pages, banners, sitemap, email/SMS templates (Hangfire), sales analytics, exports | ⏳ Planned |
| **10** | Storefront Frontend (Nuxt 4) | SSR setup, homepage, PLP, PDP (variant selector, gallery, SEO), cart drawer, checkout, account dashboard | ⏳ Planned |
| **11** | Admin Panel Frontend (Vue 3) | SPA setup, auth guards, dashboard, catalog UI (variant generator, uploader), order management, inventory UI | ⏳ Planned |
| **12** | Production Readiness | E2E tests, load testing, Docker orchestration, security review, docs sign-off | ⏳ Planned |

---

## 13. Architectural Decisions / تصمیمات معماری

| ADR | Title / عنوان | Status / وضعیت |
|---|---|---|
| **0001** | Modular Monolith Architecture | ✅ Accepted |
| **0002** | Technology Stack Selection (.NET 10, SQL Server, Nuxt 4, Vue 3) | ✅ Accepted |
| **0003** | *Planned: Event-Driven Integration for High-Scale Modules* | ⏳ Proposed |
| **0004** | *Planned: CQRS/Event Sourcing for Ordering Domain* | ⏳ Proposed |

> Full ADRs in `docs/decisions/`

---

## 14. Glossary / واژه‌نامه

| Term (EN) / اصطلاح (ان) | Term (FA) / اصطلاح (فا) | Definition / تعریف |
|---|---|---|
| **Aggregate Root** | ریشه تجمیع (Aggregate Root) | Entity that guards consistency boundary; only entry point for external changes |
| **Bounded Context** | متناظر محدود (Bounded Context) | Explicit boundary within which a domain model applies |
| **Command** | دستور (Command) | Request that changes state; returns `Result` |
| **Domain Event** | رویداد دامنه (Domain Event) | Something that happened in the domain; published after transaction commit |
| **DTO** | شیء انتقال داده (Data Transfer Object) | Shape for API serialization; no behavior |
| **Idempotency** |멱등성 (Idempotency) | Same request applied multiple times = same effect as once |
| **Modular Monolith** | مونولیت ماژولار (Modular Monolith) | Single deployable unit with strict internal module boundaries |
| **Projection / Read Model** | پروجکشن / مدل خواندنی | Denormalized view optimized for queries |
| **Repository** | مخزن (Repository) | Abstraction over persistence; mediates between domain and data mapping |
| **RowVersion / Concurrency Token** | توکن همزمانی / RowVersion | Binary stamp for optimistic concurrency control |
| **Soft Delete** | حذف نرم (Soft Delete) | Mark record as deleted instead of removing; filtered by global query filter |
| **Value Object** | شیء مقدار (Value Object) | Immutable, equality by value, no identity (e.g., `Money`, `Address`) |
| **ZarinPal** | زرین‌پال | Iranian payment gateway provider |

---

## 📄 Document Control / کنترل سند

| Field / فیلد | Value / مقدار |
|---|---|
| **Document ID** | SPEC-001 |
| **Version** | 1.0.0 |
| **Author** | Architecture Team |
| **Reviewers** | Tech Lead, Security Lead, QA Lead |
| **Approved By** | CTO / Engineering Director |
| **Classification** | Internal — Confidential |
| **Next Review** | 2026-02-18 |

---

> **Note / توجه**: This specification is a living document. Update with each architectural decision, module completion, or technology change. All changes must go through the ADR process.
> **نوت**: این مشخصات یک سند زنده است. با هر تصمیم معماری، اتمام ماژول یا تغییر تکنولوژی به‌روزرسانی شود. تمام تغییرات باید از فرآیند ADR عبور کنند.

---

**End of Specification / پایان مشخصات**
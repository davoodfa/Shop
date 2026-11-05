# Implementation Status

Last updated: Phase 8 (Advanced Shipping & Promotions Module Complete with Zone Rates, Shipments, Scoped Coupons, Eligibility & Campaigns)

## Current Status Overview
- **Phase**: Storefront Application (Nuxt 4 / Vue 3 / TypeScript) - **COMPLETE**
- **Overall Solution Health**: 92 Backend Tests Passing (59 Unit, 33 Integration) + Nuxt 4 Storefront Verified in Production SSR
- **Platform Stack**: .NET 10.0, Entity Framework Core 10.0, SQL Server, Nuxt 4 / Vue 3 / Nitro / Tailwind CSS
- **Next Phase**: Phase 9 (Customers & Reviews Modules)

---

## Completed Requirements

### Phase 0: Project Setup & Architecture Blueprint
- [x] Initialized Git repository and standard `.gitignore`.
- [x] Defined complete documentation suite in `docs/`:
  - `docs/architecture.md`
  - `docs/modules.md`
  - `docs/database-design.md`
  - `docs/api-design.md`
  - `docs/security.md`
  - `docs/frontend-architecture.md`
  - `docs/deployment.md`
  - `docs/implementation-roadmap.md`
  - `docs/decisions/0001-modular-monolith-architecture.md`
  - `docs/decisions/0002-technology-stack-selection.md`
- [x] Created .NET 10 Modular Monolith solution:
  - `src/Shop.Domain`
  - `src/Shop.Application`
  - `src/Shop.Infrastructure`
  - `src/Shop.Api`
  - `tests/Shop.UnitTests`
  - `tests/Shop.IntegrationTests`
- [x] Configured centralized build file `Directory.Build.props` for .NET 10.

### Phase 1: Core Domain & Building Blocks
- [x] Common domain base classes: `Entity<TId>`, `AggregateRoot<TId>`, `ValueObject`, `IDomainEvent`.
- [x] Domain interfaces: `IAuditableEntity`, `ISoftDeletable`, `IConcurrencyToken`.
- [x] Result pattern: `Result`, `Result<TValue>`, `Error`, `ErrorType`.
- [x] Core contracts: `IUnitOfWork`, `ICurrentUserService`, `IDateTimeProvider`, `IFileStorageService`, `IEmailService`.
- [x] Unit test suite in `Shop.UnitTests` verifying entity equality, value equality, result handling, pagination math.

### Phase 2: Database Infrastructure & Persistence Engine
- [x] EF Core 10 `ShopDbContext` configured for Microsoft SQL Server.
- [x] Automatic audit timestamping (`CreatedAtUtc`, `CreatedBy`, `LastModifiedAtUtc`, `LastModifiedBy`) on `SaveChangesAsync`.
- [x] Global query filter for `ISoftDeletable` entities (`!e.IsDeleted`) with soft-delete interceptor.
- [x] In-memory database testing harness for lightning-fast, isolated integration tests.
- [x] EF Core migrations:
  - `InitialIdentityAndInfrastructure`
  - `AddIdentityFeatures`
  - `AddCatalogModule`
  - `AddPricingAndInventoryModules`
  - `AddPurchaseAndOrderSystem`
  - `AddPaymentsAndOrderEnhancements`
  - `AddAdvancedShippingAndPromotions`

### Phase 3: Identity, Access Management & Security System
- [x] **Registration**: Validated customer registration with BCrypt hashing and email confirmation token generation.
- [x] **Login & Logout**: Secure authentication issuing short-lived JWT + Refresh Token; logout endpoint with token revocation.
- [x] **Refresh Token Rotation**: One-time use tokens; automatic rotation on refresh; automatic token reuse attack detection that invalidates all compromised sessions.
- [x] **Account Lockout**: Failed login attempt tracking (`AccessFailedCount`); automatic 15-minute lockout after 5 consecutive failures; admin unlock capability.
- [x] **Password Reset**: Cryptographically generated reset token with 2-hour expiration; password update with security stamp renewal and session invalidation.
- [x] **Email Verification**: Cryptographic confirmation token generation and verification endpoint.
- [x] **Initial System Roles**:
  - `SuperAdmin` (Full access)
  - `StoreAdmin` (Store management access)
  - `ProductManager` (Catalog & inventory access)
  - `OrderManager` (Orders & customers access)
  - `InventoryManager` (Inventory control)
  - `ContentManager` (CMS & content management)
  - `Customer` (Standard shopper role)
- [x] **Backend Permission Enforcement**:
  - Dynamic `PermissionPolicyProvider` and `PermissionAuthorizationHandler`.
  - Non-administrative customers attempting to access management endpoints receive `403 Forbidden`.
  - SuperAdmin and role-permitted staff receive `200 OK`.
- [x] **Admin Account Management**:
  - Filtered and paginated user list (`GET /api/v1/admin/users`).
  - User details (`GET /api/v1/admin/users/{id}`).
  - Staff user creation (`POST /api/v1/admin/users`).
  - Role synchronization (`PUT /api/v1/admin/users/{id}/roles`).
  - User status activation/deactivation (`PUT /api/v1/admin/users/{id}/status`).
  - Account unlock (`POST /api/v1/admin/users/{id}/unlock`).
- [x] **Role & Permission Management**:
  - Role listing with assigned permissions (`GET /api/v1/admin/roles`).
  - Role details (`GET /api/v1/admin/roles/{id}`).
  - Role creation (`POST /api/v1/admin/roles`).
  - Permission assignment (`PUT /api/v1/admin/roles/{id}/permissions`).
  - System permissions listing (`GET /api/v1/admin/permissions`).
- [x] **Session Management**:
  - Active sessions query (`GET /api/v1/auth/sessions`).
  - Single session revocation (`POST /api/v1/auth/sessions/{id}/revoke`).
  - All sessions revocation (`POST /api/v1/auth/sessions/revoke-all`).
- [x] **Initial Data Seeder**: Automated startup seeding for roles and default SuperAdmin (`admin@shop.local` / `Admin@123456`).

### Phase 4: Catalog Management Module
- [x] **Domain Entities & Aggregates**:
  - `Product`: Rich Aggregate Root with methods (`Create`, `UpdateDetails`, `Publish`, `Unpublish`, `Archive`, `AddCategory`, `SyncCategories`, `AddVariant`, `RemoveVariant`, `AddImage`, `SetMainImage`, `RemoveImage`, `AddSpecification`, `SyncSpecifications`).
  - `ProductVariant`: Independent SKU, price, compareAtPrice, costPrice, weightKg, RowVersion concurrency token, soft-deletable.
  - `ProductAttribute` & `AttributeValue`: Dynamic configurable variant attributes (e.g. Color, Size) separate from technical specifications.
  - `ProductVariantAttributeValue`: Mapping between variant and attribute values with soft-deletion.
  - `Category`: Hierarchical category aggregate with parent-child tree relationship and recursive tree navigation.
  - `Brand`: Brand aggregate with SEO slug, logo, website URL, and soft-deletion.
  - `ProductImage`: URL path reference, alt text, display order, main image indicator.
  - `ProductCategory`: Many-to-many relationship supporting primary category designation and soft-deletion.
  - `ProductSpecification`: Informational key-value specifications grouped logically (e.g. Display -> Resolution: 4K).
  - `ProductStatus`: Enum representing lifecycle states (`Draft`, `Published`, `Archived`).
- [x] **Engineering & Business Rules**:
  - **SKU Uniqueness**: Enforced at aggregate level and unique database constraint across variants.
  - **Variant Attributes vs Specifications**: Clear separation between purchasable variant attributes and informational specs.
  - **Image Storage Abstraction**: Integrated `IFileStorageService` saving images to disk (`LocalStorageService`) / CDN; only relative URLs stored in database.
  - **Historical Order Preservation**: Products and child entities implement `ISoftDeletable` so deleting a product or variant never destroys historical records.
  - **Slug & SKU Validation**: Regex validations (`^[a-z0-9]+(?:-[a-z0-9]+)*$` and `^[a-zA-Z0-9_-]+$`) enforced via FluentValidation and uniqueness checked in service layer.
- [x] **Storefront & Admin API Endpoints**:
  - `Storefront`: `GET /api/v1/storefront/catalog/products` (faceted search, pagination, category tree filtering, price filtering, sorting), `GET /api/v1/storefront/catalog/products/{slug}` (complete product detail), `GET /api/v1/storefront/catalog/categories` (hierarchical tree), `GET /api/v1/storefront/catalog/brands`.
  - `Admin Products`: Full CRUD, status transitions (`publish`, `unpublish`, `archive`), variant management, multipart image upload, main image toggling, specifications synchronization.
  - `Admin Categories`: Full hierarchical category CRUD, display order, self-parenting prevention.
  - `Admin Brands`: Full brand CRUD, website and logo management.
  - `Admin Attributes`: Attribute definitions and dynamic value management.

### Phase 5: Pricing & Inventory Modules
- [x] **Pricing Architecture**:
  - **Base & Sale Price**: Accurate handling of base price, compare-at pricing, and direct sale prices.
  - **Discounts & Scheduled Pricing**: `PriceRule` aggregate supporting percentage discounts, fixed amount discounts, and time-window scheduling (`StartDateUtc`, `EndDateUtc`, `Priority`).
  - **Tax Rules**: `TaxRule` aggregate supporting configurable rates and default assignment with explicit rounding (`MidpointRounding.AwayFromZero`).
  - **Backend-Only Final Price Authority**: `IPricingService` and `CalculatedPriceDto` calculating `BasePrice`, `DiscountAmount`, `PriceBeforeTax`, `TaxAmount`, `FinalPrice`, `Currency` ("USD"), and applied rules.
  - **Financial Precision**: All calculations strictly use `decimal(18,2)` with currency explicit.
- [x] **Inventory Architecture**:
  - **Warehouses**: `Warehouse` aggregate supporting multi-warehouse readiness, active status, and default fulfillment routing.
  - **Stock Items**: `StockItem` aggregate tracking physical stock (`QuantityOnHand`), reserved stock (`QuantityReserved`), and computed available stock (`QuantityAvailable => QuantityOnHand - QuantityReserved`).
  - **Overselling Prevention**: Invariant checks strictly disallowing reserving, dispatching, or adjusting below zero when negative stock is disallowed (`AllowNegativeStock = false`).
  - **Concurrency Safety**: High-concurrency per-variant synchronization mechanism ensuring race conditions during parallel checkout cannot oversell.
  - **Stock Reservations**: `StockReservation` with status (`Active`, `Committed`, `Released`, `Expired`) and configurable expiry time.
  - **Immutable Stock Ledger**: `StockLedgerEntry` recording every physical movement, adjustment, receipt, reservation, and release with running balances (`QuantityOnHandAfter`, `QuantityReservedAfter`, `QuantityAvailableAfter`).
  - **Stock Movements**: Inter-warehouse transfers (`StockMovement`) tracking dispatch, transit, completion, and cancellation.

### Phase 6: Cart, Checkout, Shipping, Promotions & Orders Modules
- [x] **Cart Module**: `Cart` and `CartItem` aggregates with customer and guest cart merging, coupon application, dynamic backend price recalculations.
- [x] **Promotions & Coupons**: `Coupon` aggregate supporting percentage and fixed discounts, minimum subtotal, usage limit, date windows.
- [x] **Shipping Module**: `ShippingMethod` aggregate with cost, estimated days, free shipping threshold.
- [x] **Checkout Module**: Idempotent order placement via `IdempotencyKey`, atomic stock reservation synchronization.

### Phase 7: Orders & Payments Module
- [x] **Order Domain Enhancements**:
  - `OrderAddressSnapshot`: Complete immutable address snapshot frozen at order creation time.
  - `OrderStatusHistory`: Audit log of all status transitions with comments and author.
  - `OrderCancellation`: Snapshot ValueObject recording cancellation reason, timestamp, user, and refund necessity.
  - `OrderNote`: Chronological customer-visible or internal administrative order notes.
  - State machine: `PendingPayment` -> `Paid` -> `Processing` -> `Shipped` -> `Delivered`, plus `Cancelled` and `Refunded`.
- [x] **Payment Architecture & Critical Rules**:
  - **Order Status vs Payment Status**: Decoupled lifecycle. `OrderStatus` (`PendingPayment`, `Paid`, `Processing`, etc.) is distinct from `PaymentStatus` (`Pending`, `Authorized`, `Succeeded`, `Failed`, `Cancelled`, `PartiallyRefunded`, `Refunded`).
  - **PCI-DSS Compliance**: No raw payment card numbers (PAN, CVV, PIN, expiry) are stored. Only masked references (e.g. `6037-99**-****-4321`) are retained.
  - **Extensible Gateway Provider Architecture**: `IPaymentProvider` and `IPaymentProviderFactory` enabling seamless addition of gateways (ZarinPal, Stripe, PayPal, etc.).
  - **Fake Payment Provider**: Fully-featured sandbox provider (`FakePaymentProvider`) simulating initiation, successful verification, failure simulation, invalid token handling, and refunds.
  - **Idempotent Webhook/Callback Processing**: Calling callback endpoint multiple times returns existing result safely without double-charging or duplicate status transitions.
  - **Server-to-Server Verification**: Callback verification is performed strictly on the backend.
  - **Failed Payment Safety**: Gateway errors and rejections mark the payment as `Failed` while the order remains `PendingPayment` (allowing customer to retry payment).
  - **Inventory Synchronization**:
    - Payment success automatically transitions order to `Paid` and permanently commits stock reservations in the inventory ledger.
    - Order cancellation automatically releases reserved stock back to available inventory.
  - **Refund Processing**: Full or partial refunds updating `AmountRefunded` and transitioning payment to `Refunded` and order to `Refunded`.
- [x] **Automated Tests**:
  - 7 new Unit Tests in `PaymentDomainTests.cs`.
  - 6 new End-to-End Integration Tests in `PaymentEndpointsTests.cs` (Successful flow, failed payment, duplicate callback idempotency, invalid callback, double payment prevention, order notes, and refunds).
  - Total Solution Tests: 82 passed, 0 failed.

### Phase 8: Advanced Shipping & Promotions Module
- [x] **Shipping Domain Architecture**:
  - `ShippingZone`: Geographic aggregate root supporting country, state/province, city, and wildcard postal code pattern matching (e.g. `19*`).
  - `ShippingRate`: Rule-based rate aggregate attached to zones or fallback global scope, calculating `BaseRate + (PerKgRate * weight)` with weight brackets (`MinWeightKg`, `MaxWeightKg`), minimum subtotal requirements, and free shipping thresholds (`FreeAboveSubtotal`).
  - `Shipment` & `ShipmentItem`: Package fulfillment aggregate tracking carrier, tracking number, tracking URL, shipping status progression (`Pending` -> `ReadyForPickup` -> `PickedUp` -> `InTransit` -> `OutForDelivery` -> `Delivered`), and synchronized order status updates.
  - `ShippingStatus`: Full lifecycle enum.
- [x] **Promotions & Campaign Architecture**:
  - `Coupon`: Enhanced aggregate root with percentage and fixed amount discounts, date windows, minimum order subtotal, maximum discount cap (`MaxDiscountAmount`), global usage limits, per-customer usage limits (`PerCustomerUsageLimit`), and customer eligibility rules.
  - `CustomerEligibilityType`: `AllCustomers`, `SpecificCustomers`, `FirstTimeCustomersOnly` (validated by inspecting past customer order history).
  - Product & Category Scoping: `CouponProduct` and `CouponCategory` restricting discounts strictly to qualifying items in cart/order subtotal.
  - `CouponUsage`: Immutable audit record of coupon redemption linked to customer, order, and discount amount.
  - `PromotionCampaign`: Store-wide marketing campaigns with automatic discount rules, priority ordering, and coupon combination rules (`CanCombineWithCoupons`).
- [x] **Storefront & Admin API Endpoints**:
  - `Storefront`: `POST /api/v1/storefront/shipping-methods/calculate` calculating dynamic shipping rates based on address, postal code, cart weight, and subtotal.
  - `Admin Shipping Zones`: Full CRUD for shipping zones and nested rule-based shipping rates.
  - `Admin Shipments`: Create shipments for paid orders, attach tracking number & URL, update shipping status with automatic order status synchronization (`Shipped`, `Delivered`).
  - `Admin Campaigns`: Full CRUD for promotional campaigns with priority and coupon combination controls.
- [x] **Automated Tests**:
  - 6 new Unit Tests in `ShippingDomainTests.cs` and `PromotionDomainTests.cs` (Zone matching, rule calculation with weight/free threshold, shipment lifecycle, first-time eligibility, per-customer limits, product scoping, campaign precedence).
  - 4 new End-to-End Integration Tests in `AdvancedShippingAndPromotionsTests.cs` (Zone-based fee calculation endpoint, first-time & per-customer coupon rejection, shipment fulfillment lifecycle transitioning order to Shipped/Delivered, campaign CRUD).
  - Total Solution Tests: 92 passed, 0 failed.

### Phase 9: Public Storefront Application (Nuxt 4 / Vue 3 / TypeScript)
- [x] **Framework & Architecture**:
  - Nuxt 4 (`future: { compatibilityVersion: 4 }`), Vue 3, TypeScript, Pinia, Tailwind CSS.
  - Full Server-Side Rendering (`ssr: true`) for all public pages.
  - Hybrid caching strategy via Nitro `routeRules` (ISR for `/`, `/products`, `/c/**`, `/p/**`, `/page/**`, `/contact`; strict `no-store, no-cache` for `/cart`, `/checkout`, `/profile/**`, `/auth/**`).
  - Independent API client composable (`useApi.ts`) with automated token refresh on 401 and zero token leaks in SSR HTML payloads.
  - Pinia state stores (`useAuthStore`, `useCartStore`) with persistent cookie synchronisation (`sameSite: 'lax'`).
  - Full RTL direction support (`htmlAttrs: { lang: 'fa', dir: 'rtl' }`) and Persian typography.
- [x] **Storefront Pages Implemented**:
  - `Home` (`/`): Hero banner, categories grid, newest products, features.
  - `Category` (`/c/[slug]`): Category banner, subcategories, products with sorting and pagination, 404 handling.
  - `Product Listing` (`/products`): Faceted search, category filter, brand filter, sorting, SEO-friendly pagination.
  - `Product Details` (`/p/[slug]`): Gallery with thumbnail selector, variant selector (SKU, price, stock), quantity controls, Add to Cart, specifications table.
  - `Search` (`/search`): Real-time search query with pagination, empty state, and noindex robots tag.
  - `Cart` (`/cart`): Items list, quantity adjustment, remove item, coupon code application and removal, subtotal & discount summary.
  - `Checkout` (`/checkout`): Shipping address form, shipping method selection, dynamic backend fee estimation, customer notes, order placement with idempotency key, sandbox payment gateway redirection.
  - `Payment Callback` (`/checkout/callback`): Verification with backend callback API, authority reference, status badge, order tracking link.
  - `Login` (`/auth/login`) & `Register` (`/auth/register`): Validated forms, cookie management, automatic redirect to return URL.
  - `Customer Profile` (`/profile`): User details, verification status, fast links.
  - `Orders History` (`/profile/orders`): Chronological order list, status badges, totals.
  - `Order Details` (`/profile/orders/[id]`): Frozen address snapshot, carrier tracking code & URL, item details, order cancellation for pending orders.
  - `Static CMS Pages` (`/page/[slug]`): About Us, Privacy Policy, Terms, FAQ.
  - `Contact Us` (`/contact`): Office coordinates, telephone, email, contact form, prerendered in build.
  - `404 Not Found` (`/[...all]`): Returns HTTP 404 status code with clean, user-friendly UI and home link.
- [x] **SEO & Schema.org Structured Data**:
  - Dynamic Meta Title with site name template (`%s | فروشگاه اینترنتی مدرن`).
  - Meta Description & Canonical URLs (`<link rel="canonical">`).
  - OpenGraph tags (`og:title`, `og:description`, `og:url`, `og:image`, `og:locale: 'fa_IR'`).
  - Structured Data JSON-LD (`schema.org/Product` with price, currency, availability; `schema.org/BreadcrumbList` with position and URL).
  - Dynamic `sitemap.xml` listing static pages, categories, and products.
  - Dynamic `robots.txt` disallowing personal pages and pointing to `sitemap.xml`.
- [x] **Verification**:
  - Production build (`npm run build`) completed cleanly with 0 errors.
  - Server preview run on port 3000 verified via HTTP tests (200 OK for SSR pages, 404 for unknown routes, valid XML sitemap, valid robots.txt, valid JSON-LD tags, strict no-cache headers on personal routes).

---

## In-Progress Requirements
- [ ] Phase 9: Customers & Reviews Modules.

---

## Pending Requirements
- [ ] Phase 10: CMS, SEO, Notifications & Reporting Modules
- [ ] Phase 11: Nuxt 4 Storefront Application
- [ ] Phase 12: Vue 3 Admin Panel Application
- [ ] Phase 13: Production Readiness & Containerization

---

## Failed Tests
*0 failed tests (92 passed).*

---

## Known Technical Debt
*None.*

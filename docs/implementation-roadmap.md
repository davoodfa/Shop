# Implementation Roadmap

The project is structured into clear, independently verifiable, phased increments:

## Phase 0: Project Setup, Architecture & Documentation Blueprint
- Initialize Git repository and `.gitignore`.
- Write core architectural documentation in `docs/`.
- Establish solution structure (.NET 9 Modular Monolith solution, Class Libraries, Test projects).
- Establish project conventions, result patterns, domain abstractions, exception handling, OpenAPI and Serilog configuration.

## Phase 1: Core Domain & Building Blocks
- Common domain abstractions: `Entity<TId>`, `AggregateRoot<TId>`, `ValueObject`, `IDomainEvent`.
- Result / Error pattern (`Result<T>`, `Error`).
- Common interfaces: `IUnitOfWork`, `IRepository<T>`, `ICurrentUserService`, `IDateTimeProvider`.
- Setup automated unit test foundation (`Shop.UnitTests`).

## Phase 2: Database Infrastructure & Persistence Engine
- Configure Entity Framework Core with SQL Server.
- Implement `ShopDbContext` with modular entity configurations (`IEntityTypeConfiguration<T>`).
- Soft-delete and audit trail interceptor (`SaveChangesInterceptor`).
- Concurrency token configuration.
- Initial baseline migration.
- In-memory / LocalDB test harness for integration tests.

## Phase 3: Identity & Access Management Module
- User & Role entities, PasswordHasher, TokenService (JWT + Refresh Tokens).
- Commands/Queries: Register, Login, RefreshToken, RevokeToken, GetCurrentUser.
- Authorization handlers & permission policies.
- Unit & integration tests for authentication lifecycle.

## Phase 4: Catalog, Categories, Brands & Attributes Modules
- Entities & Configurations for `Category`, `Brand`, `Product`, `ProductVariant`, `ProductAttribute`, `AttributeValue`, `ProductImage`.
- Application services and DTOs: CRUD operations, slug generation, category tree traversal, variant combination matrix.
- Public storefront catalog browsing endpoints (filtering, pagination, sorting).
- Admin management endpoints.
- Integration tests for Catalog queries and commands.

## Phase 5: Pricing & Inventory Modules
- Entities for `PriceRecord`, `InventoryItem`, `StockReservation`, `InventoryTransaction`.
- Stock reservation logic with atomic concurrency protection (`RowVersion`).
- Expiration cleanup of stale reservations via background worker.
- Unit and integration tests for inventory race conditions.

## Phase 6: Cart & Checkout Modules
- Customer and guest cart management.
- Cart item manipulation, stock validation, price recalculation.
- Checkout workflow: address selection, shipping method selection, coupon application, stock reservation.
- Order creation transaction.

## Phase 7: Orders, Shipping & Payments Modules
- Order lifecycle state machine (Draft -> PendingPayment -> Processing -> Shipped -> Delivered / Cancelled).
- Payment gateway abstraction (simulation & webhook handling).
- Shipping method calculation & shipment dispatch.
- Customer order history endpoints.
- Admin order management & tracking.

## Phase 8: Customers, Promotions & Reviews Modules
- Customer address book and profile management.
- Coupons and discount rules engine (percentage, fixed, order threshold).
- Product reviews, ratings, and moderation workflow.

## Phase 9: CMS, SEO, Notifications & Reporting Modules
- CMS: Content pages, dynamic banners, FAQs.
- SEO: Dynamic XML sitemap generator, robots.txt, metadata generator.
- Notifications: Hangfire background email sender with templating.
- Reporting: Sales summary, revenue metrics, top products, low stock alerts.

## Phase 10: Storefront Frontend (Nuxt 4 + Vue 3)
- Nuxt 4 SSR application setup with TypeScript, Tailwind CSS, Pinia.
- Homepage with banners and featured products.
- Product listing page with category filters, brand filters, sorting, and pagination.
- Product detail page with dynamic variant selector, image gallery, stock display, reviews, and SEO metadata.
- Cart drawer / page.
- Multi-step checkout.
- Customer account dashboard (orders, profile, addresses).

## Phase 11: Admin Panel Frontend (Vue 3 + Vuetify)
- Admin SPA setup with Vue 3, Pinia, Vue Router, Vuetify 3.
- Authentication & route guards for back-office roles.
- Dashboard with key metrics and low stock alerts.
- Product & Catalog management UI (rich forms, variant generator, image uploader).
- Order management UI (status transitions, tracking updates).
- Inventory ledger UI.
- Coupon & Promotion management UI.

## Phase 12: Production Readiness, Security Review & Verification
- End-to-end integration testing.
- Load & concurrency validation.
- Docker compose orchestration.
- Final documentation sign-off.

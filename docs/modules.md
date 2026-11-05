# Business Modules Specification

This document details all 19 required business modules, defining their responsibilities, domain entities, service contracts, interfaces, and cross-module dependencies.

---

## 1. Identity & Access Management
- **Responsibilities**: User registration, authentication (JWT + Refresh Tokens), password hashing (Argon2 / PBKDF2), role-based & permission-based access control (RBAC), multi-factor authentication foundation, session revocation.
- **Key Entities**: `ApplicationUser`, `Role`, `UserRole`, `RefreshToken`, `UserClaim`.
- **Services & Interfaces**: `IIdentityService`, `ITokenService`, `ICurrentUserService`, `IPasswordHasher`.
- **Dependencies**: None (Foundation module).

## 2. Catalog
- **Responsibilities**: Product master catalog, product creation, descriptions, slugs, status (Draft, Published, Archived), main image, gallery media, tags.
- **Key Entities**: `Product`, `ProductImage`, `ProductTag`.
- **Services & Interfaces**: `IProductService`, `IProductQueryService`.
- **Dependencies**: Categories, Brands, Product Variants.

## 3. Product Variants & Attributes
- **Responsibilities**: Configurable product attributes (Size, Color, Material, etc.), attribute options, SKU generation, variant combinations, variant-specific pricing adjustments and weight.
- **Key Entities**: `ProductAttribute`, `AttributeValue`, `ProductVariant`, `ProductVariantAttributeValue`.
- **Services & Interfaces**: `IVariantService`, `IAttributeService`.
- **Dependencies**: Catalog.

## 4. Categories
- **Responsibilities**: Hierarchical product categories (parent-child trees), category slug routing, banners, display ordering, category-specific filters.
- **Key Entities**: `Category`, `ProductCategory`.
- **Services & Interfaces**: `ICategoryService`.
- **Dependencies**: None (referenced by Catalog).

## 5. Brands
- **Responsibilities**: Brand registry, logos, brand metadata, brand story, SEO slugs.
- **Key Entities**: `Brand`.
- **Services & Interfaces**: `IBrandService`.
- **Dependencies**: None (referenced by Catalog).

## 6. Pricing
- **Responsibilities**: Base price, sale price, scheduled price changes, tiered volume pricing, currency formatting, tax rate calculation.
- **Key Entities**: `PriceRecord`, `TieredPrice`, `TaxRate`.
- **Services & Interfaces**: `IPricingService`, `ITaxCalculator`.
- **Dependencies**: Catalog, Product Variants.

## 7. Inventory
- **Responsibilities**: Stock level tracking per variant/SKU, stock reservation on checkout, release on cancellation/timeout, low stock threshold alerts, inventory adjustment audit log.
- **Key Entities**: `InventoryItem`, `StockReservation`, `InventoryTransaction`.
- **Services & Interfaces**: `IInventoryService`, `IStockReservationService`.
- **Dependencies**: Product Variants, Orders.

## 8. Cart
- **Responsibilities**: Persistent and guest shopping cart, item addition, quantity updates, variant selection, price snapshots, cart merging upon customer login, expiration cleanup.
- **Key Entities**: `Cart`, `CartItem`.
- **Services & Interfaces**: `ICartService`, `ICartStorageProvider`.
- **Dependencies**: Product Variants, Pricing, Inventory (for stock check).

## 9. Checkout
- **Responsibilities**: Multi-step or one-page checkout orchestration, shipping address selection, billing address, shipping method selection, payment method selection, coupon validation, stock reservation, order initialization.
- **Key Entities**: `CheckoutSession`.
- **Services & Interfaces**: `ICheckoutService`.
- **Dependencies**: Cart, Customers, Shipping, Payments, Promotions, Inventory, Orders.

## 10. Orders
- **Responsibilities**: Order lifecycle state machine (Draft, PendingPayment, PaymentConfirmed, Processing, Shipped, Delivered, Cancelled, Refunded), order items, order history, tracking numbers, atomic state transitions, invoice generation.
- **Key Entities**: `Order`, `OrderItem`, `OrderStatusHistory`, `OrderNote`, `OrderAddress`.
- **Services & Interfaces**: `IOrderService`, `IOrderQueryService`.
- **Dependencies**: Customers, Payments, Shipping, Inventory.

## 11. Payments
- **Responsibilities**: Payment transactions, gateway provider abstractions (Stripe / Local Payment Gateway / Cash on Delivery), webhook verification, refund processing, transaction auditing.
- **Key Entities**: `PaymentTransaction`, `PaymentMethod`, `Refund`.
- **Services & Interfaces**: `IPaymentService`, `IPaymentGatewayProvider`, `IPaymentWebhookHandler`.
- **Dependencies**: Orders.

## 12. Shipping
- **Responsibilities**: Shipping methods (Standard, Express, Store Pickup), shipping rate calculation by weight/zone, address formatting, shipment packages, carrier tracking integration.
- **Key Entities**: `ShippingMethod`, `ShippingZone`, `Shipment`, `ShipmentPackage`.
- **Services & Interfaces**: `IShippingService`, `IShippingRateCalculator`.
- **Dependencies**: Orders.

## 13. Customers
- **Responsibilities**: Customer profiles, address book (default billing/shipping), communication preferences, order history view, account status.
- **Key Entities**: `Customer`, `CustomerAddress`.
- **Services & Interfaces**: `ICustomerService`.
- **Dependencies**: Identity.

## 14. Promotions
- **Responsibilities**: Coupon codes, percentage/fixed discounts, minimum order value conditions, usage limits (per customer, overall), start/end active date windows.
- **Key Entities**: `Coupon`, `CouponUsage`, `PromotionRule`.
- **Services & Interfaces**: `IPromotionService`, `IDiscountCalculator`.
- **Dependencies**: Cart, Orders, Customers.

## 15. Reviews & Ratings
- **Responsibilities**: Customer product reviews, 1-5 star ratings, verified purchase validation, moderation queue (Approved, Pending, Rejected), helpfulness voting.
- **Key Entities**: `ProductReview`, `ReviewVote`.
- **Services & Interfaces**: `IReviewService`.
- **Dependencies**: Catalog, Customers, Orders (for verification).

## 16. CMS
- **Responsibilities**: Content pages (About Us, Terms, Privacy Policy), customizable banners/sliders, FAQ sections, homepage widget management.
- **Key Entities**: `ContentPage`, `Banner`, `FaqItem`.
- **Services & Interfaces**: `IContentService`, `IBannerService`.
- **Dependencies**: None.

## 17. SEO
- **Responsibilities**: Dynamic XML sitemap generation, robots.txt management, canonical URL computation, OpenGraph & Twitter Card metadata templates, Schema.org JSON-LD generation.
- **Key Entities**: `SeoMetadata`, `UrlRedirect`.
- **Services & Interfaces**: `ISeoService`, `ISitemapGenerator`.
- **Dependencies**: Catalog, Categories, CMS.

## 18. Notifications
- **Responsibilities**: Email notifications (Order confirmation, password reset, shipment status, low stock alert), SMS notification hooks, in-app admin notifications, notification template engine.
- **Key Entities**: `NotificationTemplate`, `NotificationLog`.
- **Services & Interfaces**: `INotificationService`, `IEmailSender`, `ISmsSender`.
- **Dependencies**: Hangfire (background dispatch).

## 19. Reporting
- **Responsibilities**: Sales analytics, revenue over time, top selling products, customer acquisition rates, inventory turnover, low stock reports, CSV/Excel export.
- **Key Entities**: Read-model queries / reporting views (`DailySalesSummary`, `ProductSalesSummary`).
- **Services & Interfaces**: `IReportingService`, `IAnalyticsQueryService`.
- **Dependencies**: Orders, Inventory, Customers.

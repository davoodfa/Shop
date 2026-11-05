# Database Design Specification

## 1. Primary Engine & Strategy
- **RDBMS**: Microsoft SQL Server.
- **ORM**: Entity Framework Core 10.
- **Approach**: Code-First with strongly typed Fluent API configurations (`IEntityTypeConfiguration<T>`). No data annotations contaminating domain entities.
- **Migrations**: Automated and audited migration files stored in `Shop.Infrastructure/Persistence/Migrations`.

---

## 2. Global Conventions & Standards
1. **Naming Conventions**:
   - Tables: PascalCase, pluralized (e.g. `Products`, `Orders`, `OrderItems`).
   - Primary Keys: `Id` (GUID / `uniqueidentifier` with sequential generation or `bigint` identity depending on high-insert requirements; `Guid` used for distributed entity IDs without collision).
   - Foreign Keys: `EntityNameId` (e.g. `CustomerId`, `OrderId`).
   - Indexes: `IX_TableName_ColumnName(s)`
   - Unique Constraints: `UX_TableName_ColumnName(s)`
2. **Audit & Soft Delete**:
   - Entities implement `IAuditableEntity` (`CreatedAtUtc`, `CreatedBy`, `LastModifiedAtUtc`, `LastModifiedBy`).
   - Soft-deletable entities implement `ISoftDeletable` (`IsDeleted`, `DeletedAtUtc`).
   - EF Core Global Query Filters automatically filter out soft-deleted records (`WHERE IsDeleted = 0`).
3. **Concurrency Control**:
   - High contention entities (`ProductVariant`, `InventoryItem`, `Order`) include a `byte[] RowVersion` / `ConcurrencyToken` to prevent lost updates via optimistic concurrency.
4. **Data Types & Precision**:
   - Monetary values: `decimal(18,2)` or `decimal(18,4)`. Never `float` or `double`.
   - Strings: Length-constrained `nvarchar(x)` (e.g., `nvarchar(255)`, `nvarchar(100)`). Unbounded `nvarchar(max)` only for markdown/HTML bodies.
   - Dates: UTC timestamps (`datetime2`).

---

## 3. Core Relational Schema

### Identity Schema (`Identity` or default `dbo`)
- `Users`: `Id`, `Email`, `NormalizedEmail`, `PasswordHash`, `FirstName`, `LastName`, `PhoneNumber`, `IsActive`, `EmailConfirmed`, `SecurityStamp`, `CreatedAtUtc`
- `Roles`: `Id`, `Name`, `NormalizedName`, `Description`
- `UserRoles`: `UserId`, `RoleId`
- `RefreshTokens`: `Id`, `UserId`, `Token`, `ExpiresAtUtc`, `IsRevoked`, `ReplacedByToken`, `CreatedAtUtc`
- `Permissions`: `Id`, `Code`, `Description`, `Module`
- `RolePermissions`: `RoleId`, `PermissionId`

### Catalog, Categories & Attributes Schema
- `Categories`: `Id`, `ParentCategoryId` (nullable FK), `Name`, `Slug` (unique index), `Description`, `ImageUrl`, `DisplayOrder`, `IsActive`
- `Brands`: `Id`, `Name`, `Slug` (unique index), `LogoUrl`, `Description`, `WebsiteUrl`, `IsActive`
- `Products`: `Id`, `BrandId` (nullable FK), `Name`, `Slug` (unique index), `ShortDescription`, `FullDescription`, `Status` (Draft/Published/Archived), `Sku`, `BasePrice`, `IsFeatured`, `CreatedAtUtc`
- `ProductCategories`: `ProductId`, `CategoryId`, `IsPrimary`
- `ProductAttributes`: `Id`, `Name`, `DisplayName`
- `AttributeValues`: `Id`, `AttributeId` (FK), `Value`, `DisplayOrder`
- `ProductVariants`: `Id`, `ProductId` (FK), `Sku` (unique index), `Gtin` / `Barcode`, `Price`, `CompareAtPrice`, `WeightKg`, `IsActive`, `RowVersion`
- `ProductVariantAttributeValues`: `ProductVariantId` (FK), `AttributeValueId` (FK)
- `ProductImages`: `Id`, `ProductId` (FK), `Url`, `AltText`, `DisplayOrder`, `IsMain`

### Inventory Schema
- `InventoryItems`: `Id`, `ProductVariantId` (FK, unique), `StockOnHand`, `StockReserved`, `LowStockThreshold`, `RowVersion`
- `StockReservations`: `Id`, `ProductVariantId` (FK), `CartOrSessionId`, `Quantity`, `ExpiresAtUtc`, `Status` (Active/Committed/Expired/Released)
- `InventoryTransactions`: `Id`, `InventoryItemId` (FK), `QuantityChange`, `TransactionType` (Purchase, OrderAllocation, Return, ManualAdjustment), `ReferenceId`, `CreatedAtUtc`

### Cart & Checkout Schema
- `Carts`: `Id`, `CustomerId` (nullable FK), `GuestSessionId` (nullable index), `CreatedAtUtc`, `LastActivityUtc`
- `CartItems`: `Id`, `CartId` (FK), `ProductVariantId` (FK), `Quantity`, `UnitPriceSnapshot`, `CreatedAtUtc`

### Orders & Shipping Schema
- `Orders`: `Id`, `OrderNumber` (unique formatted string, e.g. `ORD-202611-XXXX`), `CustomerId` (FK), `Status` (PendingPayment, PaymentConfirmed, Processing, Shipped, Delivered, Cancelled), `Currency`, `Subtotal`, `ShippingCost`, `DiscountAmount`, `TaxAmount`, `GrandTotal`, `ShippingAddressSnapshot`, `BillingAddressSnapshot`, `CreatedAtUtc`, `RowVersion`
- `OrderItems`: `Id`, `OrderId` (FK), `ProductVariantId` (FK), `ProductName`, `VariantName`, `Sku`, `UnitPrice`, `Quantity`, `TotalPrice`
- `OrderStatusHistories`: `Id`, `OrderId` (FK), `OldStatus`, `NewStatus`, `ChangedBy`, `Note`, `CreatedAtUtc`
- `Shipments`: `Id`, `OrderId` (FK), `ShippingMethodId` (FK), `TrackingNumber`, `Carrier`, `ShippedAtUtc`, `DeliveredAtUtc`

### Payments Schema
- `PaymentTransactions`: `Id`, `OrderId` (FK), `PaymentMethod` (Stripe, Gateway, COD), `TransactionReference`, `Amount`, `Currency`, `Status` (Pending, Successful, Failed, Refunded), `RawGatewayResponse`, `CreatedAtUtc`

### Promotions, Reviews & Content
- `Coupons`: `Id`, `Code` (unique index), `DiscountType` (Percentage, FixedAmount), `DiscountValue`, `MinOrderAmount`, `MaxDiscountAmount`, `StartDateUtc`, `EndDateUtc`, `UsageLimit`, `TimesUsed`, `IsActive`
- `ProductReviews`: `Id`, `ProductId` (FK), `CustomerId` (FK), `Rating` (1-5), `Title`, `Comment`, `Status` (PendingModeration, Approved, Rejected), `IsVerifiedPurchase`, `CreatedAtUtc`
- `ContentPages`: `Id`, `Title`, `Slug` (unique index), `HtmlContent`, `IsPublished`, `MetaTitle`, `MetaDescription`
- `Banners`: `Id`, `Title`, `ImageUrl`, `TargetUrl`, `Position`, `DisplayOrder`, `IsActive`

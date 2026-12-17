using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Shop.Application.Common;
using Shop.Domain.Common;
using Shop.Domain.Modules.Bootstrap;
using Shop.Domain.Modules.Identity;

namespace Shop.Infrastructure.Persistence;

public class ShopDbContext : DbContext, IUnitOfWork
{
    private readonly ICurrentUserService? _currentUserService;
    private readonly IDateTimeProvider? _dateTimeProvider;

    public ShopDbContext(
        DbContextOptions<ShopDbContext> options,
        ICurrentUserService? currentUserService = null,
        IDateTimeProvider? dateTimeProvider = null)
        : base(options)
    {
        _currentUserService = currentUserService;
        _dateTimeProvider = dateTimeProvider;
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<CustomerAddress> CustomerAddresses => Set<CustomerAddress>();
    public DbSet<OtpVerification> OtpVerifications => Set<OtpVerification>();

    // Catalog Module
    public DbSet<Shop.Domain.Modules.Catalog.Category> Categories => Set<Shop.Domain.Modules.Catalog.Category>();
    public DbSet<Shop.Domain.Modules.Catalog.Brand> Brands => Set<Shop.Domain.Modules.Catalog.Brand>();
    public DbSet<Shop.Domain.Modules.Catalog.Product> Products => Set<Shop.Domain.Modules.Catalog.Product>();
    public DbSet<Shop.Domain.Modules.Catalog.ProductVariant> ProductVariants => Set<Shop.Domain.Modules.Catalog.ProductVariant>();
    public DbSet<Shop.Domain.Modules.Catalog.ProductAttribute> ProductAttributes => Set<Shop.Domain.Modules.Catalog.ProductAttribute>();
    public DbSet<Shop.Domain.Modules.Catalog.AttributeValue> AttributeValues => Set<Shop.Domain.Modules.Catalog.AttributeValue>();
    public DbSet<Shop.Domain.Modules.Catalog.ProductImage> ProductImages => Set<Shop.Domain.Modules.Catalog.ProductImage>();
    public DbSet<Shop.Domain.Modules.Catalog.ProductSpecification> ProductSpecifications => Set<Shop.Domain.Modules.Catalog.ProductSpecification>();
    public DbSet<Shop.Domain.Modules.Catalog.ProductCategory> ProductCategories => Set<Shop.Domain.Modules.Catalog.ProductCategory>();
    public DbSet<Shop.Domain.Modules.Catalog.ProductVariantAttributeValue> ProductVariantAttributeValues => Set<Shop.Domain.Modules.Catalog.ProductVariantAttributeValue>();

    // Pricing Module
    public DbSet<Shop.Domain.Modules.Pricing.TaxRule> TaxRules => Set<Shop.Domain.Modules.Pricing.TaxRule>();
    public DbSet<Shop.Domain.Modules.Pricing.PriceRule> PriceRules => Set<Shop.Domain.Modules.Pricing.PriceRule>();

    // Inventory Module
    public DbSet<Shop.Domain.Modules.Inventory.Warehouse> Warehouses => Set<Shop.Domain.Modules.Inventory.Warehouse>();
    public DbSet<Shop.Domain.Modules.Inventory.StockItem> StockItems => Set<Shop.Domain.Modules.Inventory.StockItem>();
    public DbSet<Shop.Domain.Modules.Inventory.StockReservation> StockReservations => Set<Shop.Domain.Modules.Inventory.StockReservation>();
    public DbSet<Shop.Domain.Modules.Inventory.StockLedgerEntry> StockLedgerEntries => Set<Shop.Domain.Modules.Inventory.StockLedgerEntry>();
    public DbSet<Shop.Domain.Modules.Inventory.StockMovement> StockMovements => Set<Shop.Domain.Modules.Inventory.StockMovement>();

    // Cart Module
    public DbSet<Shop.Domain.Modules.Cart.Cart> Carts => Set<Shop.Domain.Modules.Cart.Cart>();
    public DbSet<Shop.Domain.Modules.Cart.CartItem> CartItems => Set<Shop.Domain.Modules.Cart.CartItem>();

    // Promotions Module
    public DbSet<Shop.Domain.Modules.Promotions.Coupon> Coupons => Set<Shop.Domain.Modules.Promotions.Coupon>();
    public DbSet<Shop.Domain.Modules.Promotions.CouponUsage> CouponUsages => Set<Shop.Domain.Modules.Promotions.CouponUsage>();
    public DbSet<Shop.Domain.Modules.Promotions.CouponProduct> CouponProducts => Set<Shop.Domain.Modules.Promotions.CouponProduct>();
    public DbSet<Shop.Domain.Modules.Promotions.CouponCategory> CouponCategories => Set<Shop.Domain.Modules.Promotions.CouponCategory>();
    public DbSet<Shop.Domain.Modules.Promotions.PromotionCampaign> PromotionCampaigns => Set<Shop.Domain.Modules.Promotions.PromotionCampaign>();

    // Shipping Module
    public DbSet<Shop.Domain.Modules.Shipping.ShippingMethod> ShippingMethods => Set<Shop.Domain.Modules.Shipping.ShippingMethod>();
    public DbSet<Shop.Domain.Modules.Shipping.ShippingZone> ShippingZones => Set<Shop.Domain.Modules.Shipping.ShippingZone>();
    public DbSet<Shop.Domain.Modules.Shipping.ShippingRate> ShippingRates => Set<Shop.Domain.Modules.Shipping.ShippingRate>();
    public DbSet<Shop.Domain.Modules.Shipping.Shipment> Shipments => Set<Shop.Domain.Modules.Shipping.Shipment>();
    public DbSet<Shop.Domain.Modules.Shipping.ShipmentItem> ShipmentItems => Set<Shop.Domain.Modules.Shipping.ShipmentItem>();

    // Orders Module
    public DbSet<Shop.Domain.Modules.Orders.Order> Orders => Set<Shop.Domain.Modules.Orders.Order>();
    public DbSet<Shop.Domain.Modules.Orders.OrderItem> OrderItems => Set<Shop.Domain.Modules.Orders.OrderItem>();
    public DbSet<Shop.Domain.Modules.Orders.OrderStatusHistory> OrderStatusHistories => Set<Shop.Domain.Modules.Orders.OrderStatusHistory>();
    public DbSet<Shop.Domain.Modules.Orders.OrderNote> OrderNotes => Set<Shop.Domain.Modules.Orders.OrderNote>();

    // Payments Module
    public DbSet<Shop.Domain.Modules.Payments.Payment> Payments => Set<Shop.Domain.Modules.Payments.Payment>();
    public DbSet<Shop.Domain.Modules.Payments.PaymentAttempt> PaymentAttempts => Set<Shop.Domain.Modules.Payments.PaymentAttempt>();
    public DbSet<Shop.Domain.Modules.Payments.PaymentTransaction> PaymentTransactions => Set<Shop.Domain.Modules.Payments.PaymentTransaction>();
    public DbSet<Shop.Domain.Modules.Payments.PaymentGateway> PaymentGateways => Set<Shop.Domain.Modules.Payments.PaymentGateway>();

    // CMS Module
    public DbSet<Shop.Domain.Modules.Cms.CmsPage> CmsPages => Set<Shop.Domain.Modules.Cms.CmsPage>();
    public DbSet<Shop.Domain.Modules.Cms.Banner> Banners => Set<Shop.Domain.Modules.Cms.Banner>();
    public DbSet<Shop.Domain.Modules.Cms.Menu> Menus => Set<Shop.Domain.Modules.Cms.Menu>();
    public DbSet<Shop.Domain.Modules.Cms.MenuItem> MenuItems => Set<Shop.Domain.Modules.Cms.MenuItem>();
    public DbSet<Shop.Domain.Modules.Cms.HomeSection> HomeSections => Set<Shop.Domain.Modules.Cms.HomeSection>();
    public DbSet<Shop.Domain.Modules.Cms.LandingPage> LandingPages => Set<Shop.Domain.Modules.Cms.LandingPage>();
    public DbSet<Shop.Domain.Modules.Cms.Article> Articles => Set<Shop.Domain.Modules.Cms.Article>();
    public DbSet<Shop.Domain.Modules.Cms.MediaAsset> MediaAssets => Set<Shop.Domain.Modules.Cms.MediaAsset>();

    // SEO Module
    public DbSet<Shop.Domain.Modules.Seo.UrlRedirect> UrlRedirects => Set<Shop.Domain.Modules.Seo.UrlRedirect>();
    public DbSet<Shop.Domain.Modules.Seo.SeoTemplate> SeoTemplates => Set<Shop.Domain.Modules.Seo.SeoTemplate>();
    public DbSet<Shop.Domain.Modules.Seo.SitemapEntry> SitemapEntries => Set<Shop.Domain.Modules.Seo.SitemapEntry>();
    public DbSet<Shop.Domain.Modules.Seo.SeoMetadata> SeoMetadata => Set<Shop.Domain.Modules.Seo.SeoMetadata>();

    // Reviews Module
    public DbSet<Shop.Domain.Modules.Reviews.ProductReview> ProductReviews => Set<Shop.Domain.Modules.Reviews.ProductReview>();

    // Notifications Module
    public DbSet<Shop.Domain.Modules.Notifications.NotificationTemplate> NotificationTemplates => Set<Shop.Domain.Modules.Notifications.NotificationTemplate>();
    public DbSet<Shop.Domain.Modules.Notifications.NotificationLog> NotificationLogs => Set<Shop.Domain.Modules.Notifications.NotificationLog>();
    public DbSet<Shop.Domain.Modules.Notifications.SmsConfiguration> SmsConfigurations => Set<Shop.Domain.Modules.Notifications.SmsConfiguration>();

    // Bootstrap Module
    public DbSet<StoreBootstrapState> StoreBootstrapStates => Set<StoreBootstrapState>();
    public DbSet<SeedBatch> SeedBatches => Set<SeedBatch>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Apply all entity configurations in this assembly
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ShopDbContext).Assembly);

        // Apply soft delete global query filter to all ISoftDeletable entities
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (typeof(ISoftDeletable).IsAssignableFrom(entityType.ClrType))
            {
                var parameter = Expression.Parameter(entityType.ClrType, "e");
                var property = Expression.Property(parameter, nameof(ISoftDeletable.IsDeleted));
                var notDeleted = Expression.Not(property);
                var lambda = Expression.Lambda(notDeleted, parameter);

                modelBuilder.Entity(entityType.ClrType).HasQueryFilter(lambda);
            }
        }
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var now = _dateTimeProvider?.UtcNow ?? DateTime.UtcNow;
        var currentUserId = _currentUserService?.UserId?.ToString();

        foreach (var entry in ChangeTracker.Entries<IAuditableEntity>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.CreatedAtUtc = now;
                entry.Entity.CreatedBy = currentUserId;
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Entity.LastModifiedAtUtc = now;
                entry.Entity.LastModifiedBy = currentUserId;
            }
        }

        foreach (var entry in ChangeTracker.Entries<ISoftDeletable>())
        {
            if (entry.State == EntityState.Deleted)
            {
                entry.State = EntityState.Modified;
                entry.Entity.IsDeleted = true;
                entry.Entity.DeletedAtUtc = now;
                entry.Entity.DeletedBy = currentUserId;
            }
        }

        return await base.SaveChangesAsync(cancellationToken);
    }
}

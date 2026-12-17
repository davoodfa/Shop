using System.Text;
using Hangfire;
using Hangfire.SqlServer;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Tokens;
using Shop.Application.Common;
using Shop.Application.Modules.Cart;
using Shop.Application.Modules.Catalog;
using Shop.Application.Modules.Checkout;
using Shop.Application.Modules.Identity;
using Shop.Application.Modules.Inventory;
using Shop.Application.Modules.Orders;
using Shop.Application.Modules.Payments;
using Shop.Application.Modules.Pricing;
using Shop.Application.Modules.Promotions;
using Shop.Application.Modules.Shipping;
using Shop.Infrastructure.Authentication;
using Shop.Infrastructure.Persistence;
using Shop.Infrastructure.Services;
using Shop.Infrastructure.Services.Inventory;
using Shop.Infrastructure.Services.Payments;

namespace Shop.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // 1. Database Persistence
        var useInMemory = configuration.GetValue<bool>("UseInMemoryDatabase", false);
        var connectionString = configuration.GetConnectionString("DefaultConnection") 
            ?? "Server=(localdb)\\mssqllocaldb;Database=ShopDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True";

        services.AddDbContext<ShopDbContext>((sp, options) =>
        {
            if (useInMemory)
            {
                var inMemoryDbName = configuration.GetConnectionString("DefaultConnection") ?? "ShopTestDb";
                options.UseInMemoryDatabase(inMemoryDbName);
            }
            else
            {
                options.UseSqlServer(connectionString, sqlOptions =>
                {
                    sqlOptions.MigrationsAssembly(typeof(ShopDbContext).Assembly.FullName);
                    sqlOptions.EnableRetryOnFailure(maxRetryCount: 3, maxRetryDelay: TimeSpan.FromSeconds(5), errorNumbersToAdd: null);
                });
            }

            options.ConfigureWarnings(warnings => warnings.Ignore(RelationalEventId.PendingModelChangesWarning));
        });

        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<ShopDbContext>());

        // 2. JWT Authentication & Token Service
        var jwtSection = configuration.GetSection(JwtSettings.SectionName);
        services.Configure<JwtSettings>(jwtSection);
        var jwtSettings = jwtSection.Get<JwtSettings>() ?? new JwtSettings();

        services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
        })
        .AddJwtBearer(options =>
        {
            options.RequireHttpsMetadata = jwtSettings.RequireHttpsMetadata;
            options.SaveToken = true;
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.SecretKey)),
                ValidateIssuer = true,
                ValidIssuer = jwtSettings.Issuer,
                ValidateAudience = true,
                ValidAudience = jwtSettings.Audience,
                ValidateLifetime = true,
                ClockSkew = TimeSpan.Zero
            };
        });

        // 3. Permission-based Authorization
        services.AddSingleton<IAuthorizationPolicyProvider, PermissionPolicyProvider>();
        services.AddScoped<IAuthorizationHandler, PermissionAuthorizationHandler>();

        // 4. Hangfire Background Jobs
        var useHangfire = configuration.GetValue<bool>("Hangfire:Enabled", false);
        if (useHangfire)
        {
            services.AddHangfire(config => config
                .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
                .UseSimpleAssemblyNameTypeSerializer()
                .UseRecommendedSerializerSettings()
                .UseSqlServerStorage(connectionString, new SqlServerStorageOptions
                {
                    CommandBatchMaxTimeout = TimeSpan.FromMinutes(5),
                    SlidingInvisibilityTimeout = TimeSpan.FromMinutes(5),
                    QueuePollInterval = TimeSpan.Zero,
                    UseRecommendedIsolationLevel = true,
                    DisableGlobalLocks = true
                }));

            services.AddHangfireServer();
        }

        // 5. Identity & Core Services
        services.AddHttpContextAccessor();
        services.AddScoped<IPasswordHasherService, PasswordHasherService>();
        services.AddScoped<ITokenService, TokenService>();
        services.AddScoped<IIdentityService, IdentityService>();
        services.AddScoped<ICustomerAddressService, CustomerAddressService>();
        services.AddScoped<IUserManagementService, UserManagementService>();
        services.AddScoped<IRoleManagementService, RoleManagementService>();
        services.AddScoped<ICurrentUserService, CurrentUserService>();
        services.AddSingleton<IDateTimeProvider, DateTimeProvider>();

        // 6. Storage & Catalog Services
        services.AddScoped<IFileStorageService, LocalStorageService>();
        services.AddScoped<ICategoryService, CategoryService>();
        services.AddScoped<IBrandService, BrandService>();
        services.AddScoped<IAttributeService, AttributeService>();
        services.AddScoped<Shop.Application.Modules.Catalog.ICatalogService, CatalogService>();

        // 7. Pricing & Inventory Services
        services.AddScoped<IPricingService, PricingService>();
        services.AddScoped<IInventoryService, InventoryService>();

        // 8. Purchase System: Cart, Promotions, Shipping, Orders, Checkout
        services.AddScoped<IPromotionService, PromotionService>();
        services.AddScoped<IShippingService, ShippingService>();
        services.AddScoped<ICartService, CartService>();
        services.AddScoped<IOrderService, OrderService>();
        services.AddScoped<ICheckoutService, CheckoutService>();

        // 9. Payment System
        services.AddHttpClient<ZibalPaymentProvider>();
        services.AddScoped<IPaymentProvider, FakePaymentProvider>();
        services.AddScoped<IPaymentProvider, ZarinPalPaymentProvider>();
        services.AddScoped<IPaymentProvider, ZibalPaymentProvider>();
        services.AddScoped<IPaymentProviderFactory, PaymentProviderFactory>();
        services.AddScoped<IPaymentService, PaymentService>();

        // 10. Notifications & Messaging
        services.AddHttpClient<Shop.Infrastructure.Services.Notifications.SmsIrProvider>();
        services.AddSingleton<Shop.Infrastructure.Services.Notifications.MockSmsProvider>();
        services.AddSingleton<Shop.Application.Modules.Notifications.ISmsProvider>(sp => sp.GetRequiredService<Shop.Infrastructure.Services.Notifications.MockSmsProvider>());
        services.AddScoped<Shop.Application.Modules.Notifications.ISmsProvider, Shop.Infrastructure.Services.Notifications.SmsIrProvider>();
        services.AddScoped<Shop.Application.Modules.Notifications.ISmsProviderFactory, Shop.Infrastructure.Services.Notifications.SmsProviderFactory>();
        services.AddScoped<Shop.Application.Modules.Notifications.ISmsConfigurationService, Shop.Infrastructure.Services.Notifications.SmsConfigurationService>();
        services.AddSingleton<Shop.Application.Modules.Notifications.IEmailSenderService, Shop.Infrastructure.Services.Notifications.MockEmailSenderService>();
        services.AddSingleton<Shop.Infrastructure.Services.Notifications.NotificationBackgroundDispatcher>();
        services.AddSingleton<Shop.Infrastructure.Services.Notifications.INotificationBackgroundDispatcher>(sp => sp.GetRequiredService<Shop.Infrastructure.Services.Notifications.NotificationBackgroundDispatcher>());
        services.AddHostedService<Shop.Infrastructure.Services.Notifications.NotificationBackgroundWorker>();
        services.AddScoped<Shop.Infrastructure.Services.Notifications.INotificationJob, Shop.Infrastructure.Services.Notifications.NotificationJob>();
        services.AddScoped<Shop.Application.Modules.Notifications.INotificationService, Shop.Infrastructure.Services.Notifications.NotificationService>();

        // 11. Reporting & Background Job Processing
        services.AddScoped<Shop.Application.Modules.Reports.IReportingService, Shop.Infrastructure.Services.Reporting.ReportingService>();
        services.AddSingleton<Shop.Infrastructure.Services.Reporting.InMemoryReportExportQueue>();
        services.AddSingleton<Shop.Application.Modules.Reports.IReportExportQueue>(sp => sp.GetRequiredService<Shop.Infrastructure.Services.Reporting.InMemoryReportExportQueue>());
        services.AddHostedService<Shop.Infrastructure.Services.Reporting.ReportExportBackgroundService>();

        // 12. Inventory Background Services
        services.Configure<ExpiredReservationReleaseOptions>(configuration.GetSection(ExpiredReservationReleaseOptions.SectionName));
        services.AddHostedService<ExpiredReservationReleaseService>();

        // 13. Bootstrap & Store Setup Services
        services.AddScoped<Shop.Application.Modules.Bootstrap.IDemoDataManagementService, Shop.Infrastructure.Services.DemoDataManagementService>();
        services.AddScoped<Shop.Application.Modules.Bootstrap.IStoreSetupService, Shop.Infrastructure.Services.StoreSetupService>();

        return services;
    }
}

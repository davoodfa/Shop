using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Shop.Application.Modules.Identity;
using Shop.Domain.Modules.Identity;

namespace Shop.Infrastructure.Persistence;

public static class IdentityDataSeeder
{
    public static async Task SeedAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ShopDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasherService>();
        var configuration = scope.ServiceProvider.GetRequiredService<IConfiguration>();
        var environment = scope.ServiceProvider.GetService<IHostEnvironment>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("IdentityDataSeeder");

        try
        {
            // 1. Seed Roles
            var existingRoles = await context.Roles
                .Include(r => r.Permissions)
                .ToListAsync();

            var roleDefinitions = new Dictionary<string, (string Description, string[] Permissions)>
            {
                [Roles.SuperAdmin] = ("Full system administrative access", Permissions.All.ToArray()),
                [Roles.StoreAdmin] = ("Store administration access", new[]
                {
                    Permissions.Catalog.View, Permissions.Catalog.Manage,
                    Permissions.Inventory.View, Permissions.Inventory.Manage,
                    Permissions.Orders.View, Permissions.Orders.Manage,
                    Permissions.Content.Manage, Permissions.Customers.View,
                    Permissions.Settings.Manage, Permissions.Reports.View,
                    Permissions.Notifications.View, Permissions.Notifications.Manage, Permissions.Notifications.Send
                }),
                [Roles.ProductManager] = ("Product and catalog management", new[]
                {
                    Permissions.Catalog.View, Permissions.Catalog.Manage,
                    Permissions.Inventory.View
                }),
                [Roles.OrderManager] = ("Order fulfillment and customer management", new[]
                {
                    Permissions.Orders.View, Permissions.Orders.Manage,
                    Permissions.Customers.View
                }),
                [Roles.InventoryManager] = ("Inventory control and stock management", new[]
                {
                    Permissions.Inventory.View, Permissions.Inventory.Manage,
                    Permissions.Catalog.View
                }),
                [Roles.ContentManager] = ("CMS pages, banners and blog management", new[]
                {
                    Permissions.Content.Manage, Permissions.Catalog.View
                }),
                [Roles.Customer] = ("Registered store customer", Array.Empty<string>())
            };

            foreach (var (roleName, (desc, permissions)) in roleDefinitions)
            {
                var role = existingRoles.FirstOrDefault(r => r.NormalizedName == roleName.ToUpperInvariant());
                if (role is null)
                {
                    role = new Role(Guid.NewGuid(), roleName, desc);
                    foreach (var p in permissions)
                    {
                        role.AddPermission(p);
                    }
                    context.Roles.Add(role);
                }
            }

            await context.SaveChangesAsync();

            // 2. Seed Default SuperAdmin if none exists
            var superAdminRole = await context.Roles
                .FirstAsync(r => r.NormalizedName == Roles.SuperAdmin.ToUpperInvariant());

            var adminExists = await context.Users
                .AnyAsync(u => u.UserRoles.Any(ur => ur.RoleId == superAdminRole.Id));

            if (!adminExists)
            {
                var isProd = environment?.IsProduction() ?? false;
                var adminEmail = configuration["SeedAdmin:Email"];
                var adminPassword = configuration["SeedAdmin:Password"];

                if (isProd)
                {
                    if (string.IsNullOrWhiteSpace(adminEmail) || string.IsNullOrWhiteSpace(adminPassword))
                    {
                        logger.LogWarning("Production environment detected: Default administrator was NOT seeded because 'SeedAdmin:Email' and 'SeedAdmin:Password' are not configured via secure environment variables.");
                        return;
                    }
                }
                else
                {
                    adminEmail = !string.IsNullOrWhiteSpace(adminEmail) ? adminEmail : "admin@shop.local";
                    adminPassword = !string.IsNullOrWhiteSpace(adminPassword) ? adminPassword : "Admin@123456";
                }

                var defaultAdmin = User.Create(
                    adminEmail,
                    hasher.HashPassword(adminPassword),
                    "System",
                    "Administrator",
                    "09120000000");

                defaultAdmin.AddRole(superAdminRole.Id);
                defaultAdmin.ConfirmEmail(defaultAdmin.GenerateEmailConfirmationToken(DateTime.UtcNow), DateTime.UtcNow);

                context.Users.Add(defaultAdmin);
                await context.SaveChangesAsync();
                logger.LogInformation("Seeded SuperAdmin user: {Email}", adminEmail);
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "An error occurred during identity data seeding.");
        }
    }
}

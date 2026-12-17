namespace Shop.Domain.Modules.Identity;

public static class Roles
{
    public const string SuperAdmin = "SuperAdmin";
    public const string StoreAdmin = "StoreAdmin";
    public const string ProductManager = "ProductManager";
    public const string OrderManager = "OrderManager";
    public const string InventoryManager = "InventoryManager";
    public const string ContentManager = "ContentManager";
    public const string Customer = "Customer";

    public static readonly IReadOnlyList<string> All = new[]
    {
        SuperAdmin,
        StoreAdmin,
        ProductManager,
        OrderManager,
        InventoryManager,
        ContentManager,
        Customer
    };
}

public static class Permissions
{
    public static class Catalog
    {
        public const string View = "catalog.view";
        public const string Manage = "catalog.manage";
    }

    public static class Inventory
    {
        public const string View = "inventory.view";
        public const string Manage = "inventory.manage";
    }

    public static class Pricing
    {
        public const string View = "pricing.view";
        public const string Manage = "pricing.manage";
    }

    public static class Orders
    {
        public const string View = "orders.view";
        public const string Manage = "orders.manage";
    }

    public static class Payments
    {
        public const string View = "payments.view";
        public const string Manage = "payments.manage";
    }

    public static class Shipping
    {
        public const string Manage = "shipping.manage";
    }

    public static class Promotions
    {
        public const string Manage = "promotions.manage";
    }

    public static class Content
    {
        public const string Manage = "content.manage";
    }

    public static class Customers
    {
        public const string View = "customers.view";
        public const string Manage = "customers.manage";
    }

    public static class Users
    {
        public const string View = "users.view";
        public const string Manage = "users.manage";
    }

    public static class RolesManagement
    {
        public const string Manage = "roles.manage";
    }

    public static class Settings
    {
        public const string Manage = "settings.manage";
    }

    public static class Reports
    {
        public const string View = "reports.view";
    }

    public static class Notifications
    {
        public const string View = "notifications.view";
        public const string Manage = "notifications.manage";
        public const string Send = "notifications.send";
    }

    public static IReadOnlyList<string> All => new[]
    {
        Catalog.View,
        Catalog.Manage,
        Inventory.View,
        Inventory.Manage,
        Pricing.View,
        Pricing.Manage,
        Orders.View,
        Orders.Manage,
        Payments.View,
        Payments.Manage,
        Shipping.Manage,
        Promotions.Manage,
        Content.Manage,
        Customers.View,
        Customers.Manage,
        Users.View,
        Users.Manage,
        RolesManagement.Manage,
        Settings.Manage,
        Reports.View,
        Notifications.View,
        Notifications.Manage,
        Notifications.Send
    };
}

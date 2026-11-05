namespace Shop.Domain.Modules.Identity;

public static class Roles
{
    public const string SuperAdmin = "SuperAdmin";
    public const string StoreManager = "StoreManager";
    public const string Customer = "Customer";
}

public static class Permissions
{
    public static class Catalog
    {
        public const string View = "catalog.view";
        public const string Manage = "catalog.manage";
    }

    public static class Orders
    {
        public const string View = "orders.view";
        public const string Manage = "orders.manage";
    }

    public static class Inventory
    {
        public const string View = "inventory.view";
        public const string Manage = "inventory.manage";
    }

    public static class Customers
    {
        public const string View = "customers.view";
        public const string Manage = "customers.manage";
    }

    public static class Promotions
    {
        public const string Manage = "promotions.manage";
    }

    public static class Settings
    {
        public const string Manage = "settings.manage";
    }
}

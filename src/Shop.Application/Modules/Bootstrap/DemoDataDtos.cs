using Shop.Domain.Modules.Bootstrap;

namespace Shop.Application.Modules.Bootstrap;

public record DemoDataStatusDto(
    BootstrapStatus Status,
    string StatusDescription,
    string? SeedVersion,
    DateTime? SeededAtUtc,
    DateTime? PurgedAtUtc,
    string? PurgedBy,
    int DemoCategoriesCount,
    int TotalCategoriesCount,
    int DemoBrandsCount,
    int TotalBrandsCount,
    int DemoProductsCount,
    int TotalProductsCount,
    int DemoVariantsCount,
    int TotalVariantsCount,
    int DemoImagesCount,
    int DemoBannersCount,
    int DemoCmsSectionsCount,
    int DemoCouponsCount,
    int RealOrdersCount,
    StoreSetupStatus SetupStatus,
    int ActiveSetupStep,
    bool CanPurge,
    bool CanReinstall,
    bool IsDevEnvironment
);

public record DemoDataPreviewDto(
    int CategoriesToDelete,
    int BrandsToDelete,
    int ProductsToDelete,
    int ProductsToArchive, // Demo products referenced by real orders
    int VariantsToDelete,
    int VariantsToArchive,
    int ImagesToDelete,
    int BannersToDelete,
    int CouponsToDelete,
    int CampaignsToDelete,
    int WarehousesToDelete,
    int ShippingMethodsToDelete,
    int PhysicalFilesToDelete,
    int PhysicalFilesPreserved, // Shared files or referenced by real data
    List<string> SampleFilesToDelete,
    List<string> DependencyWarnings,
    bool HasOrdersReferencingDemoData
);

public record DemoPurgeResultDto(
    bool Success,
    string Message,
    int CategoriesDeleted,
    int BrandsDeleted,
    int ProductsDeleted,
    int ProductsArchived,
    int VariantsDeleted,
    int VariantsArchived,
    int ImagesDeleted,
    int BannersDeleted,
    int CouponsDeleted,
    int PhysicalFilesDeleted,
    int PhysicalFilesFailed,
    DateTime PurgedAtUtc
);

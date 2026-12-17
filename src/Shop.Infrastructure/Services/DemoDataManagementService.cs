using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Shop.Application.Modules.Bootstrap;
using Shop.Domain.Common;
using Shop.Domain.Modules.Bootstrap;
using Shop.Domain.Modules.Catalog;
using Shop.Infrastructure.Persistence;

namespace Shop.Infrastructure.Services;

public class DemoDataManagementService : IDemoDataManagementService
{
    private readonly ShopDbContext _context;
    private readonly IWebHostEnvironment _env;
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<DemoDataManagementService> _logger;

    public DemoDataManagementService(
        ShopDbContext context,
        IWebHostEnvironment env,
        IServiceProvider serviceProvider,
        ILogger<DemoDataManagementService> logger)
    {
        _context = context;
        _env = env;
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    public async Task<DemoDataStatusDto> GetStatusAsync(CancellationToken cancellationToken = default)
    {
        var bootstrap = await _context.StoreBootstrapStates
            .OrderByDescending(s => s.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

        var status = bootstrap?.Status ?? (await _context.Categories.AnyAsync(c => c.DataOrigin == DataOrigin.DemoSeed || c.Slug == "fresh-fruits", cancellationToken)
            ? BootstrapStatus.DemoSeeded
            : BootstrapStatus.NotInitialized);

        var demoCategories = await _context.Categories.CountAsync(c => c.DataOrigin == DataOrigin.DemoSeed, cancellationToken);
        var totalCategories = await _context.Categories.CountAsync(cancellationToken);

        var demoBrands = await _context.Brands.CountAsync(b => b.DataOrigin == DataOrigin.DemoSeed, cancellationToken);
        var totalBrands = await _context.Brands.CountAsync(cancellationToken);

        var demoProducts = await _context.Products.CountAsync(p => p.DataOrigin == DataOrigin.DemoSeed, cancellationToken);
        var totalProducts = await _context.Products.CountAsync(cancellationToken);

        var demoVariants = await _context.ProductVariants.CountAsync(v => v.DataOrigin == DataOrigin.DemoSeed, cancellationToken);
        var totalVariants = await _context.ProductVariants.CountAsync(cancellationToken);

        var demoImages = await _context.ProductImages.CountAsync(i => i.DataOrigin == DataOrigin.DemoSeed, cancellationToken);
        var demoBanners = await _context.Banners.CountAsync(b => b.DataOrigin == DataOrigin.DemoSeed, cancellationToken);
        var demoCmsSections = await _context.HomeSections.CountAsync(h => h.DataOrigin == DataOrigin.DemoSeed, cancellationToken);
        var demoCoupons = await _context.Coupons.CountAsync(c => c.DataOrigin == DataOrigin.DemoSeed, cancellationToken);

        var realOrders = await _context.Orders.CountAsync(cancellationToken);

        var statusDesc = status switch
        {
            BootstrapStatus.NotInitialized => "فروشگاه اولیه راه‌اندازی نشده است",
            BootstrapStatus.DemoSeeded => "اطلاعات نمونه فروشگاه سوپرمارکتی مستقر است",
            BootstrapStatus.DemoPurged => "اطلاعات نمونه با موفقیت پاک‌سازی شده و فروشگاه آماده راه‌اندازی است",
            BootstrapStatus.CustomStore => "فروشگاه اختصاصی و واقعی پیکربندی و منتشر شده است",
            _ => "نامشخص"
        };

        var isDev = !_env.IsProduction();
        var canPurge = status == BootstrapStatus.DemoSeeded || demoProducts > 0;
        var canReinstall = isDev && (status == BootstrapStatus.DemoPurged || status == BootstrapStatus.NotInitialized);

        return new DemoDataStatusDto(
            Status: status,
            StatusDescription: statusDesc,
            SeedVersion: bootstrap?.SeedVersion ?? "1.0.0",
            SeededAtUtc: bootstrap?.SeededAtUtc,
            PurgedAtUtc: bootstrap?.PurgedAtUtc,
            PurgedBy: bootstrap?.PurgedBy,
            DemoCategoriesCount: demoCategories,
            TotalCategoriesCount: totalCategories,
            DemoBrandsCount: demoBrands,
            TotalBrandsCount: totalBrands,
            DemoProductsCount: demoProducts,
            TotalProductsCount: totalProducts,
            DemoVariantsCount: demoVariants,
            TotalVariantsCount: totalVariants,
            DemoImagesCount: demoImages,
            DemoBannersCount: demoBanners,
            DemoCmsSectionsCount: demoCmsSections,
            DemoCouponsCount: demoCoupons,
            RealOrdersCount: realOrders,
            SetupStatus: bootstrap?.SetupStatus ?? StoreSetupStatus.NotStarted,
            ActiveSetupStep: bootstrap?.ActiveStep ?? 1,
            CanPurge: canPurge,
            CanReinstall: canReinstall,
            IsDevEnvironment: isDev
        );
    }

    public async Task<DemoDataPreviewDto> GetPreviewAsync(CancellationToken cancellationToken = default)
    {
        var demoVariants = await _context.ProductVariants
            .Where(v => v.DataOrigin == DataOrigin.DemoSeed)
            .Select(v => new { v.Id, v.ProductId })
            .ToListAsync(cancellationToken);

        var orderedVariantIds = await _context.OrderItems
            .Select(oi => oi.ProductVariantId)
            .Distinct()
            .ToListAsync(cancellationToken);

        var archivedVariantIds = demoVariants
            .Where(v => orderedVariantIds.Contains(v.Id))
            .Select(v => v.Id)
            .ToHashSet();

        var archivedProductIds = demoVariants
            .Where(v => archivedVariantIds.Contains(v.Id))
            .Select(v => v.ProductId)
            .Distinct()
            .ToHashSet();

        var totalDemoProducts = await _context.Products.CountAsync(p => p.DataOrigin == DataOrigin.DemoSeed, cancellationToken);
        var productsToArchive = archivedProductIds.Count;
        var productsToDelete = totalDemoProducts - productsToArchive;

        var totalDemoVariants = demoVariants.Count;
        var variantsToArchive = archivedVariantIds.Count;
        var variantsToDelete = totalDemoVariants - variantsToArchive;

        var categoriesToDelete = await _context.Categories.CountAsync(c => c.DataOrigin == DataOrigin.DemoSeed, cancellationToken);
        var brandsToDelete = await _context.Brands.CountAsync(b => b.DataOrigin == DataOrigin.DemoSeed, cancellationToken);
        var imagesToDelete = await _context.ProductImages.CountAsync(i => i.DataOrigin == DataOrigin.DemoSeed, cancellationToken);
        var bannersToDelete = await _context.Banners.CountAsync(b => b.DataOrigin == DataOrigin.DemoSeed, cancellationToken);
        var couponsToDelete = await _context.Coupons.CountAsync(c => c.DataOrigin == DataOrigin.DemoSeed, cancellationToken);
        var campaignsToDelete = await _context.PromotionCampaigns.CountAsync(c => c.DataOrigin == DataOrigin.DemoSeed, cancellationToken);
        var warehousesToDelete = await _context.Warehouses.CountAsync(w => w.DataOrigin == DataOrigin.DemoSeed, cancellationToken);
        var shippingToDelete = await _context.ShippingMethods.CountAsync(s => s.DataOrigin == DataOrigin.DemoSeed, cancellationToken);

        // Files analysis
        var demoFileUrls = await _context.ProductImages
            .Where(i => i.DataOrigin == DataOrigin.DemoSeed)
            .Select(i => new { i.Url, i.ProductId })
            .ToListAsync(cancellationToken);

        var candidateFileUrls = demoFileUrls
            .Where(i => !archivedProductIds.Contains(i.ProductId))
            .Select(i => i.Url)
            .Concat(await _context.Categories.Where(c => c.DataOrigin == DataOrigin.DemoSeed && c.ImageUrl != null).Select(c => c.ImageUrl!).ToListAsync(cancellationToken))
            .Concat(await _context.Brands.Where(b => b.DataOrigin == DataOrigin.DemoSeed && b.LogoUrl != null).Select(b => b.LogoUrl!).ToListAsync(cancellationToken))
            .Concat(await _context.Banners.Where(b => b.DataOrigin == DataOrigin.DemoSeed).Select(b => b.ImageUrl).ToListAsync(cancellationToken))
            .Where(u => !string.IsNullOrWhiteSpace(u) && u.StartsWith("/uploads/"))
            .Distinct()
            .ToList();

        var preservedFileUrls = demoFileUrls
            .Where(i => archivedProductIds.Contains(i.ProductId))
            .Select(i => i.Url)
            .Distinct()
            .ToHashSet();

        var sampleFiles = candidateFileUrls.Where(u => !preservedFileUrls.Contains(u)).Take(10).ToList();
        var filesPreserved = candidateFileUrls.Count(u => preservedFileUrls.Contains(u)) + preservedFileUrls.Count(u => !candidateFileUrls.Contains(u));
        var filesToDelete = candidateFileUrls.Count(u => !preservedFileUrls.Contains(u));

        var warnings = new List<string>();
        if (variantsToArchive > 0)
        {
            warnings.Add($"تعداد {variantsToArchive} تنوع کالا و {productsToArchive} محصول در سفارش‌های واقعی مشتریان استفاده شده‌اند. جهت حفظ صحت مالی و حسابداری، این اقلام حذف فیزیکی نمی‌شوند بلکه بایگانی شده و از ویترین فروشگاه خارج می‌گردند.");
        }

        if (totalDemoProducts == 0 && categoriesToDelete == 0)
        {
            warnings.Add("هیچ اطلاعات نمونه‌ای جهت پاک‌سازی یافت نشد.");
        }

        return new DemoDataPreviewDto(
            CategoriesToDelete: categoriesToDelete,
            BrandsToDelete: brandsToDelete,
            ProductsToDelete: Math.Max(0, productsToDelete),
            ProductsToArchive: productsToArchive,
            VariantsToDelete: Math.Max(0, variantsToDelete),
            VariantsToArchive: variantsToArchive,
            ImagesToDelete: imagesToDelete,
            BannersToDelete: bannersToDelete,
            CouponsToDelete: couponsToDelete,
            CampaignsToDelete: campaignsToDelete,
            WarehousesToDelete: warehousesToDelete,
            ShippingMethodsToDelete: shippingToDelete,
            PhysicalFilesToDelete: filesToDelete,
            PhysicalFilesPreserved: filesPreserved,
            SampleFilesToDelete: sampleFiles,
            DependencyWarnings: warnings,
            HasOrdersReferencingDemoData: variantsToArchive > 0
        );
    }

    public async Task<DemoPurgeResultDto> PurgeDemoDataAsync(string adminUserId, string adminUsername, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Administrator {AdminUser} initiated safe demo data purge.", adminUsername);

        if (_context.Database.IsRelational())
        {
            var strategy = _context.Database.CreateExecutionStrategy();
            return await strategy.ExecuteAsync(async () =>
            {
                using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
                try
                {
                    var result = await ExecutePurgeInternalAsync(adminUsername, cancellationToken);
                    await transaction.CommitAsync(cancellationToken);
                    return result;
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync(cancellationToken);
                    _logger.LogError(ex, "Failed to purge demo data. Transaction rolled back.");
                    throw;
                }
            });
        }
        else
        {
            return await ExecutePurgeInternalAsync(adminUsername, cancellationToken);
        }
    }

    private async Task<DemoPurgeResultDto> ExecutePurgeInternalAsync(string adminUsername, CancellationToken cancellationToken)
    {
        // 1. Identify demo variants referenced by orders
                var orderedVariantIds = await _context.OrderItems
                    .Select(oi => oi.ProductVariantId)
                    .Distinct()
                    .ToListAsync(cancellationToken);

                var allDemoVariants = await _context.ProductVariants
                    .Where(v => v.DataOrigin == DataOrigin.DemoSeed)
                    .ToListAsync(cancellationToken);

                var variantsToArchive = allDemoVariants
                    .Where(v => orderedVariantIds.Contains(v.Id))
                    .ToList();

                var variantIdsToDelete = allDemoVariants
                    .Where(v => !orderedVariantIds.Contains(v.Id))
                    .Select(v => v.Id)
                    .ToHashSet();

                var archivedProductIds = variantsToArchive.Select(v => v.ProductId).ToHashSet();

                // Archive variants that have orders
                foreach (var v in variantsToArchive)
                {
                    v.IsDeleted = true;
                    v.DeletedAtUtc = DateTime.UtcNow;
                    v.DeletedBy = adminUsername;
                }

                // Load demo products
                var allDemoProducts = await _context.Products
                    .Include(p => p.Images)
                    .Include(p => p.Variants)
                    .Where(p => p.DataOrigin == DataOrigin.DemoSeed)
                    .ToListAsync(cancellationToken);

                var productsToArchive = allDemoProducts.Where(p => archivedProductIds.Contains(p.Id)).ToList();
                var productsToDelete = allDemoProducts.Where(p => !archivedProductIds.Contains(p.Id)).ToList();

                // Archive products that have ordered variants
                foreach (var p in productsToArchive)
                {
                    p.Unpublish();
                    p.IsDeleted = true;
                    p.DeletedAtUtc = DateTime.UtcNow;
                    p.DeletedBy = adminUsername;
                }

                // Collect file URLs from products/variants/categories/brands/banners about to be deleted
                var filesCandidateForDeletion = new List<string>();
                foreach (var p in productsToDelete)
                {
                    filesCandidateForDeletion.AddRange(p.Images.Select(img => img.Url));
                }

                // 2. Delete Cart Items for all purged/archived demo variants
                var allDemoVariantIds = allDemoVariants.Select(v => v.Id).ToHashSet();
                var cartItemsToDelete = await _context.CartItems
                    .Where(ci => allDemoVariantIds.Contains(ci.ProductVariantId))
                    .ToListAsync(cancellationToken);
                _context.CartItems.RemoveRange(cartItemsToDelete);

                // 3. Delete Stock Reservations & Ledger for variants to be deleted
                var reservationsToDelete = await _context.StockReservations
                    .Where(sr => variantIdsToDelete.Contains(sr.ProductVariantId))
                    .ToListAsync(cancellationToken);
                _context.StockReservations.RemoveRange(reservationsToDelete);

                var ledgerToDelete = await _context.StockLedgerEntries
                    .Where(le => variantIdsToDelete.Contains(le.ProductVariantId))
                    .ToListAsync(cancellationToken);
                _context.StockLedgerEntries.RemoveRange(ledgerToDelete);

                var stockItemsToDelete = await _context.StockItems
                    .Where(si => variantIdsToDelete.Contains(si.ProductVariantId))
                    .ToListAsync(cancellationToken);
                _context.StockItems.RemoveRange(stockItemsToDelete);

                var stockMovementsToDelete = await _context.StockMovements
                    .Where(sm => variantIdsToDelete.Contains(sm.ProductVariantId))
                    .ToListAsync(cancellationToken);
                _context.StockMovements.RemoveRange(stockMovementsToDelete);

                // 4. Delete Product Variant Attributes, Specifications & Reviews
                var productIdsToDelete = productsToDelete.Select(p => p.Id).ToHashSet();

                var reviewsToDelete = await _context.ProductReviews
                    .Where(r => productIdsToDelete.Contains(r.ProductId))
                    .ToListAsync(cancellationToken);
                _context.ProductReviews.RemoveRange(reviewsToDelete);

                var variantAttrsToDelete = await _context.ProductVariantAttributeValues
                    .Where(va => variantIdsToDelete.Contains(va.ProductVariantId))
                    .ToListAsync(cancellationToken);
                _context.ProductVariantAttributeValues.RemoveRange(variantAttrsToDelete);

                var specsToDelete = await _context.ProductSpecifications
                    .Where(s => productIdsToDelete.Contains(s.ProductId))
                    .ToListAsync(cancellationToken);
                _context.ProductSpecifications.RemoveRange(specsToDelete);

                var imagesToDelete = await _context.ProductImages
                    .Where(i => productIdsToDelete.Contains(i.ProductId))
                    .ToListAsync(cancellationToken);
                _context.ProductImages.RemoveRange(imagesToDelete);

                var productCatsToDelete = await _context.ProductCategories
                    .Where(pc => productIdsToDelete.Contains(pc.ProductId))
                    .ToListAsync(cancellationToken);
                _context.ProductCategories.RemoveRange(productCatsToDelete);

                var variantsToDelete = allDemoVariants.Where(v => variantIdsToDelete.Contains(v.Id)).ToList();
                _context.ProductVariants.RemoveRange(variantsToDelete);

                _context.Products.RemoveRange(productsToDelete);

                // 5. Delete Demo Coupons & Campaigns
                var demoCoupons = await _context.Coupons
                    .Include(c => c.ApplicableProducts)
                    .Include(c => c.ApplicableCategories)
                    .Include(c => c.Usages)
                    .Where(c => c.DataOrigin == DataOrigin.DemoSeed)
                    .ToListAsync(cancellationToken);
                _context.Coupons.RemoveRange(demoCoupons);

                var demoCampaigns = await _context.PromotionCampaigns
                    .Where(c => c.DataOrigin == DataOrigin.DemoSeed)
                    .ToListAsync(cancellationToken);
                _context.PromotionCampaigns.RemoveRange(demoCampaigns);

                // 6. Delete Demo Categories & Brands
                var demoCategories = await _context.Categories
                    .Where(c => c.DataOrigin == DataOrigin.DemoSeed)
                    .ToListAsync(cancellationToken);
                foreach (var c in demoCategories)
                {
                    if (c.ImageUrl != null) filesCandidateForDeletion.Add(c.ImageUrl);
                }
                _context.Categories.RemoveRange(demoCategories);

                var demoBrands = await _context.Brands
                    .Where(b => b.DataOrigin == DataOrigin.DemoSeed)
                    .ToListAsync(cancellationToken);
                foreach (var b in demoBrands)
                {
                    if (b.LogoUrl != null) filesCandidateForDeletion.Add(b.LogoUrl);
                }
                _context.Brands.RemoveRange(demoBrands);

                // 7. Delete Demo Banners & Home Sections
                var demoBanners = await _context.Banners
                    .Where(b => b.DataOrigin == DataOrigin.DemoSeed)
                    .ToListAsync(cancellationToken);
                foreach (var b in demoBanners)
                {
                    filesCandidateForDeletion.Add(b.ImageUrl);
                }
                _context.Banners.RemoveRange(demoBanners);

                var demoHomeSections = await _context.HomeSections
                    .Where(h => h.DataOrigin == DataOrigin.DemoSeed)
                    .ToListAsync(cancellationToken);
                _context.HomeSections.RemoveRange(demoHomeSections);

                // 8. Delete Demo Shipping Methods & Unused Demo Warehouses
                var demoShipping = await _context.ShippingMethods
                    .Where(s => s.DataOrigin == DataOrigin.DemoSeed)
                    .ToListAsync(cancellationToken);
                _context.ShippingMethods.RemoveRange(demoShipping);

                var remainingStockWarehouseIds = await _context.StockItems
                    .Where(si => !variantIdsToDelete.Contains(si.ProductVariantId))
                    .Select(si => si.WarehouseId)
                    .Distinct()
                    .ToListAsync(cancellationToken);

                var demoWarehouses = await _context.Warehouses
                    .Where(w => w.DataOrigin == DataOrigin.DemoSeed && !remainingStockWarehouseIds.Contains(w.Id))
                    .ToListAsync(cancellationToken);
                _context.Warehouses.RemoveRange(demoWarehouses);

                // 9. Update Bootstrap State
                var bootstrap = await _context.StoreBootstrapStates
                    .OrderByDescending(s => s.CreatedAtUtc)
                    .FirstOrDefaultAsync(cancellationToken);

                if (bootstrap is null)
                {
                    bootstrap = StoreBootstrapState.Initialize();
                    _context.StoreBootstrapStates.Add(bootstrap);
                }
                bootstrap.MarkDemoPurged(adminUsername);

                // Mark any active SeedBatch as purged
                var activeBatches = await _context.SeedBatches
                    .Where(b => !b.IsPurged)
                    .ToListAsync(cancellationToken);
                foreach (var batch in activeBatches)
                {
                    batch.MarkPurged(adminUsername);
                }

                await _context.SaveChangesAsync(cancellationToken);

                // 10. Perform Physical File Storage Cleanup (Post DB-Commit Safe Check)
                var webRoot = _env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
                var storefrontPublicRoot = Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "..", "storefront", "public"));
                int physicalFilesDeleted = 0;
                int physicalFilesFailed = 0;

                var distinctUrls = filesCandidateForDeletion
                    .Where(u => !string.IsNullOrWhiteSpace(u) && u.StartsWith("/uploads/"))
                    .Distinct()
                    .ToList();

                foreach (var fileUrl in distinctUrls)
                {
                    try
                    {
                        // Reference check across remaining database records
                        var isStillReferenced = await _context.ProductImages.AnyAsync(i => i.Url == fileUrl, cancellationToken)
                            || await _context.Categories.AnyAsync(c => c.ImageUrl == fileUrl, cancellationToken)
                            || await _context.Brands.AnyAsync(b => b.LogoUrl == fileUrl, cancellationToken)
                            || await _context.Banners.AnyAsync(b => b.ImageUrl == fileUrl, cancellationToken);

                        if (!isStillReferenced)
                        {
                            var relativePath = fileUrl.TrimStart('/', '\\').Replace('/', Path.DirectorySeparatorChar);
                            var fullPath = Path.Combine(webRoot, relativePath);

                            if (File.Exists(fullPath))
                            {
                                File.Delete(fullPath);
                                physicalFilesDeleted++;
                            }

                            var sfPath = Path.Combine(storefrontPublicRoot, relativePath);
                            if (File.Exists(sfPath))
                            {
                                File.Delete(sfPath);
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Failed to delete physical file {FileUrl} during demo purge.", fileUrl);
                        physicalFilesFailed++;
                    }
                }

                _logger.LogInformation("Demo data purge completed. Products: {PDel} deleted, {PArch} archived. Files: {FDel} deleted, {FFail} failed.",
                    productsToDelete.Count, productsToArchive.Count, physicalFilesDeleted, physicalFilesFailed);

                return new DemoPurgeResultDto(
                    Success: true,
                    Message: "پاک‌سازی اطلاعات نمونه با موفقیت انجام شد.",
                    CategoriesDeleted: demoCategories.Count,
                    BrandsDeleted: demoBrands.Count,
                    ProductsDeleted: productsToDelete.Count,
                    ProductsArchived: productsToArchive.Count,
                    VariantsDeleted: variantsToDelete.Count,
                    VariantsArchived: variantsToArchive.Count,
                    ImagesDeleted: imagesToDelete.Count,
                    BannersDeleted: demoBanners.Count,
                    CouponsDeleted: demoCoupons.Count,
                    PhysicalFilesDeleted: physicalFilesDeleted,
                    PhysicalFilesFailed: physicalFilesFailed,
                    PurgedAtUtc: DateTime.UtcNow
                );
    }

    public async Task<bool> ReinstallDemoDataAsync(string adminUserId, string adminUsername, CancellationToken cancellationToken = default)
    {
        if (_env.IsProduction())
        {
            throw new InvalidOperationException("نصب مجدد اطلاعات نمونه در محیط پروداکشن مجاز نمی‌باشد.");
        }

        _logger.LogInformation("Administrator {AdminUser} initiated demo data reinstall in development environment.", adminUsername);
        await GroceryDemoDataSeeder.SeedAsync(_serviceProvider, forceSeed: true);
        return true;
    }
}

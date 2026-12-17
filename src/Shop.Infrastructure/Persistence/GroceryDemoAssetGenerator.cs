using System.Text;

namespace Shop.Infrastructure.Persistence;

public static class GroceryDemoAssetGenerator
{
    public static void EnsureSeedAssets(string rootDir, string webRootDir)
    {
        var seedDir = Path.Combine(rootDir, "seed-assets");
        var uploadsDir = Path.Combine(webRootDir, "uploads");

        var subDirs = new[] { "categories", "brands", "banners", "products", "articles", "store" };
        foreach (var sub in subDirs)
        {
            var seedSub = Path.Combine(seedDir, sub);
            var uploadsSub = Path.Combine(uploadsDir, sub);
            Directory.CreateDirectory(seedSub);
            Directory.CreateDirectory(uploadsSub);

            // Sync all physical files from seed-assets to web uploads directory
            if (Directory.Exists(seedSub))
            {
                foreach (var file in Directory.GetFiles(seedSub))
                {
                    var destFile = Path.Combine(uploadsSub, Path.GetFileName(file));
                    if (!File.Exists(destFile) || new FileInfo(file).Length != new FileInfo(destFile).Length)
                    {
                        try
                        {
                            File.Copy(file, destFile, overwrite: true);
                        }
                        catch (IOException)
                        {
                            // In case file is in use by another thread
                        }
                    }
                }
            }
        }
    }

    public static void EnsureProductAsset(string rootDir, string webRootDir, string slug, string title, string icon, string unit, string brandName, string color1, string color2)
    {
        var seedDir = Path.Combine(rootDir, "seed-assets", "products");
        var uploadsDir = Path.Combine(webRootDir, "uploads", "products");

        // Prefer existing .webp real image
        var webpSeed = Path.Combine(seedDir, $"{slug}.webp");
        var webpUpload = Path.Combine(uploadsDir, $"{slug}.webp");

        if (File.Exists(webpSeed) && !File.Exists(webpUpload))
        {
            try
            {
                File.Copy(webpSeed, webpUpload, overwrite: true);
            }
            catch (IOException) { }
        }
    }
}

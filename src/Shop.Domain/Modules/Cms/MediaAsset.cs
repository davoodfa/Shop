using Shop.Domain.Common;

namespace Shop.Domain.Modules.Cms;

public class MediaAsset : Entity<Guid>, ISoftDeletable, IProvenanceEntity
{
    public string FileName { get; private set; } = string.Empty;
    public string StorageFileName { get; private set; } = string.Empty;
    public string FileUrl { get; private set; } = string.Empty;
    public string ContentType { get; private set; } = string.Empty;
    public long FileSize { get; private set; }
    public int? Width { get; private set; }
    public int? Height { get; private set; }
    public string? AltText { get; private set; }
    public string? Title { get; private set; }
    public string Folder { get; private set; } = "general";

    // Provenance
    public DataOrigin DataOrigin { get; set; } = DataOrigin.Administrator;
    public Guid? SeedBatchId { get; set; }
    public bool IsSystemProtected { get; set; } = false;

    public void SetProvenance(DataOrigin origin, Guid? seedBatchId = null, bool isProtected = false)
    {
        DataOrigin = origin;
        SeedBatchId = seedBatchId;
        IsSystemProtected = isProtected;
    }

    public DateTime CreatedAtUtc { get; private set; } = DateTime.UtcNow;
    public DateTime? UpdatedAtUtc { get; private set; }

    // Soft delete
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAtUtc { get; set; }
    public string? DeletedBy { get; set; }

    private MediaAsset() { }

    public static MediaAsset Create(
        string fileName,
        string storageFileName,
        string fileUrl,
        string contentType,
        long fileSize,
        int? width = null,
        int? height = null,
        string? altText = null,
        string? title = null,
        string folder = "general")
    {
        return new MediaAsset
        {
            Id = Guid.NewGuid(),
            FileName = fileName.Trim(),
            StorageFileName = storageFileName.Trim(),
            FileUrl = fileUrl.Trim(),
            ContentType = contentType.Trim().ToLowerInvariant(),
            FileSize = fileSize,
            Width = width,
            Height = height,
            AltText = altText?.Trim(),
            Title = string.IsNullOrWhiteSpace(title) ? Path.GetFileNameWithoutExtension(fileName) : title.Trim(),
            Folder = string.IsNullOrWhiteSpace(folder) ? "general" : folder.Trim().ToLowerInvariant(),
            CreatedAtUtc = DateTime.UtcNow
        };
    }

    public void UpdateMetadata(string? title, string? altText)
    {
        Title = title?.Trim();
        AltText = altText?.Trim();
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void SetDimensions(int width, int height)
    {
        Width = width;
        Height = height;
        UpdatedAtUtc = DateTime.UtcNow;
    }
}

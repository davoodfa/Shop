using Shop.Domain.Common;

namespace Shop.Domain.Modules.Bootstrap;

public class SeedBatch : Entity<Guid>, IAuditableEntity
{
    public string SeedVersion { get; private set; } = "1.0.0";
    public string BatchName { get; private set; } = string.Empty;
    public DateTime SeededAtUtc { get; private set; } = DateTime.UtcNow;
    public DateTime? PurgedAtUtc { get; private set; }
    public string? PurgedBy { get; private set; }
    public bool IsPurged { get; private set; } = false;
    public int ItemCount { get; private set; }
    public string? MetadataJson { get; private set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public string? CreatedBy { get; set; }
    public DateTime? LastModifiedAtUtc { get; set; }
    public string? LastModifiedBy { get; set; }

    private SeedBatch() { }

    public static SeedBatch Create(string seedVersion, string batchName, int itemCount, string? metadataJson = null)
    {
        return new SeedBatch
        {
            Id = Guid.NewGuid(),
            SeedVersion = seedVersion,
            BatchName = batchName,
            ItemCount = itemCount,
            MetadataJson = metadataJson,
            SeededAtUtc = DateTime.UtcNow,
            CreatedAtUtc = DateTime.UtcNow
        };
    }

    public void MarkPurged(string? purgedBy)
    {
        IsPurged = true;
        PurgedAtUtc = DateTime.UtcNow;
        PurgedBy = purgedBy;
        LastModifiedAtUtc = DateTime.UtcNow;
        LastModifiedBy = purgedBy;
    }
}

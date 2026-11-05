using Shop.Domain.Common;

namespace Shop.Domain.Modules.Seo;

public class UrlRedirect : Entity<Guid>, ISoftDeletable
{
    public string SourcePath { get; private set; } = string.Empty;
    public string TargetPath { get; private set; } = string.Empty;
    public int StatusCode { get; private set; } = 301; // 301 (Permanent), 302 (Temporary)
    public bool IsActive { get; private set; } = true;
    public long HitsCount { get; private set; }
    public DateTime? LastAccessedAtUtc { get; private set; }
    public string? Notes { get; private set; }

    public DateTime CreatedAtUtc { get; private set; } = DateTime.UtcNow;
    public DateTime? UpdatedAtUtc { get; private set; }

    // Soft delete
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAtUtc { get; set; }
    public string? DeletedBy { get; set; }

    private UrlRedirect() { }

    public static UrlRedirect Create(string sourcePath, string targetPath, int statusCode = 301, bool isActive = true, string? notes = null)
    {
        var cleanedSource = NormalizePath(sourcePath);
        var cleanedTarget = NormalizePath(targetPath);

        return new UrlRedirect
        {
            Id = Guid.NewGuid(),
            SourcePath = cleanedSource,
            TargetPath = cleanedTarget,
            StatusCode = statusCode == 302 ? 302 : 301,
            IsActive = isActive,
            Notes = notes?.Trim(),
            HitsCount = 0,
            CreatedAtUtc = DateTime.UtcNow
        };
    }

    public void Update(string sourcePath, string targetPath, int statusCode, bool isActive, string? notes)
    {
        SourcePath = NormalizePath(sourcePath);
        TargetPath = NormalizePath(targetPath);
        StatusCode = statusCode == 302 ? 302 : 301;
        IsActive = isActive;
        Notes = notes?.Trim();
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void RecordHit(DateTime utcNow)
    {
        HitsCount++;
        LastAccessedAtUtc = utcNow;
    }

    private static string NormalizePath(string path)
    {
        if (string.IsNullOrWhiteSpace(path)) return "/";
        var trimmed = path.Trim();
        if (!trimmed.StartsWith("/"))
        {
            trimmed = "/" + trimmed;
        }
        if (trimmed.Length > 1 && trimmed.EndsWith("/"))
        {
            trimmed = trimmed.TrimEnd('/');
        }
        return trimmed.ToLowerInvariant();
    }
}

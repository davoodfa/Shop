using System.Text;
using System.Text.RegularExpressions;

namespace Shop.Application.Common;

public static class MediaSecurityHelper
{
    private static readonly HashSet<string> AllowedImageExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".webp", ".avif", ".svg"
    };

    private static readonly HashSet<string> AllowedDocExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".pdf", ".docx", ".xlsx", ".txt"
    };

    private static readonly Dictionary<string, string[]> AllowedMimeTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        [".jpg"] = new[] { "image/jpeg", "image/pjpeg" },
        [".jpeg"] = new[] { "image/jpeg", "image/pjpeg" },
        [".png"] = new[] { "image/png" },
        [".webp"] = new[] { "image/webp" },
        [".avif"] = new[] { "image/avif" },
        [".svg"] = new[] { "image/svg+xml", "text/xml", "application/xml" },
        [".pdf"] = new[] { "application/pdf" },
        [".docx"] = new[] { "application/vnd.openxmlformats-officedocument.wordprocessingml.document" },
        [".xlsx"] = new[] { "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet" },
        [".txt"] = new[] { "text/plain" }
    };

    private static readonly Regex SvgDangerousTagsRegex = new(@"<(script|foreignobject|iframe|embed|object|applet)[^>]*>[\s\S]*?</\1>", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex SvgSelfClosingDangerousRegex = new(@"<(script|foreignobject|iframe|embed|object|applet)[^>]*/>", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex SvgOnEventsRegex = new(@"\s+on[a-z]+\s*=\s*(""[^""]*""|'[^']*'|[^\s>]+)", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex SvgJavascriptHrefsRegex = new(@"(href|xlink:href)\s*=\s*[""']\s*javascript:[^""']*[""']", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public static bool IsAllowedExtension(string extension)
    {
        if (string.IsNullOrWhiteSpace(extension)) return false;
        var ext = extension.Trim().ToLowerInvariant();
        if (!ext.StartsWith('.')) ext = "." + ext;
        return AllowedImageExtensions.Contains(ext) || AllowedDocExtensions.Contains(ext);
    }

    public static bool IsMimeTypeConsistentWithExtension(string? contentType, string extension)
    {
        if (string.IsNullOrWhiteSpace(contentType)) return true;
        var cleanType = contentType.Trim().ToLowerInvariant();
        if (cleanType == "application/octet-stream") return true;

        var ext = extension.Trim().ToLowerInvariant();
        if (!ext.StartsWith('.')) ext = "." + ext;

        if (AllowedMimeTypes.TryGetValue(ext, out var mimes))
        {
            return mimes.Any(m => string.Equals(m, cleanType, StringComparison.OrdinalIgnoreCase));
        }

        return true;
    }

    public static bool ValidateMagicBytes(byte[] buffer, string extension)
    {
        if (buffer == null || buffer.Length < 3) return false;
        var ext = extension.Trim().ToLowerInvariant();
        if (!ext.StartsWith('.')) ext = "." + ext;

        switch (ext)
        {
            case ".jpg":
            case ".jpeg":
                // JPEG starts with FF D8 FF
                return buffer.Length >= 3 && buffer[0] == 0xFF && buffer[1] == 0xD8 && buffer[2] == 0xFF;

            case ".png":
                // PNG starts with 89 50 4E 47 0D 0A 1A 0A
                return buffer.Length >= 8 &&
                       buffer[0] == 0x89 && buffer[1] == 0x50 && buffer[2] == 0x4E && buffer[3] == 0x47 &&
                       buffer[4] == 0x0D && buffer[5] == 0x0A && buffer[6] == 0x1A && buffer[7] == 0x0A;

            case ".webp":
                // WebP starts with RIFF (bytes 0-3) and WEBP (bytes 8-11)
                if (buffer.Length < 12) return false;
                var isRiff = buffer[0] == 'R' && buffer[1] == 'I' && buffer[2] == 'F' && buffer[3] == 'F';
                var isWebp = buffer[8] == 'W' && buffer[9] == 'E' && buffer[10] == 'B' && buffer[11] == 'P';
                return isRiff && isWebp;

            case ".avif":
                // AVIF ftyp box at byte 4
                if (buffer.Length < 12) return false;
                var isFtyp = buffer[4] == 'f' && buffer[5] == 't' && buffer[6] == 'y' && buffer[7] == 'p';
                return isFtyp;

            case ".pdf":
                // PDF starts with %PDF
                return buffer.Length >= 4 && buffer[0] == '%' && buffer[1] == 'P' && buffer[2] == 'D' && buffer[3] == 'F';

            case ".svg":
                // SVG is XML/text containing <svg
                var text = Encoding.UTF8.GetString(buffer.Take(1024).ToArray()).TrimStart();
                return text.Contains("<svg", StringComparison.OrdinalIgnoreCase);

            default:
                return true;
        }
    }

    public static string SanitizeSvg(string rawSvg)
    {
        if (string.IsNullOrWhiteSpace(rawSvg)) return string.Empty;

        var clean = SvgDangerousTagsRegex.Replace(rawSvg, string.Empty);
        clean = SvgSelfClosingDangerousRegex.Replace(clean, string.Empty);
        clean = SvgOnEventsRegex.Replace(clean, string.Empty);
        clean = SvgJavascriptHrefsRegex.Replace(clean, string.Empty);

        return clean.Trim();
    }

    public static string GetSafeStorageFileName(string originalFileName)
    {
        var ext = Path.GetExtension(originalFileName).ToLowerInvariant();
        return $"{Guid.NewGuid():N}{ext}";
    }
}

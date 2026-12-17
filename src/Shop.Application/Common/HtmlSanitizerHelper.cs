using System.Text.RegularExpressions;

namespace Shop.Application.Common;

public static class HtmlSanitizerHelper
{
    private static readonly Regex ScriptTagRegex = new(@"<script[^>]*>[\s\S]*?</script>", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex StyleTagRegex = new(@"<style[^>]*>[\s\S]*?</style>", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex ObjectTagRegex = new(@"<(object|embed|applet|iframe|frame|frameset)[^>]*>[\s\S]*?</\1>", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex SelfClosingDangerousRegex = new(@"<(object|embed|applet|iframe|frame|frameset)[^>]*/>", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex OnEventRegex = new(@"\s+on[a-z]+\s*=\s*(""[^""]*""|'[^']*'|[^\s>]+)", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex JavascriptHrefRegex = new(@"href\s*=\s*[""']\s*javascript:[^""']*[""']", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex JavascriptSrcRegex = new(@"src\s*=\s*[""']\s*javascript:[^""']*[""']", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex DataExecutableRegex = new(@"href\s*=\s*[""']\s*data:text/html[^""']*[""']", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public static string Sanitize(string? rawHtml)
    {
        if (string.IsNullOrWhiteSpace(rawHtml)) return string.Empty;

        var sanitized = rawHtml;

        // Strip scripts, styles, iframes, objects, embeds
        sanitized = ScriptTagRegex.Replace(sanitized, string.Empty);
        sanitized = StyleTagRegex.Replace(sanitized, string.Empty);
        sanitized = ObjectTagRegex.Replace(sanitized, string.Empty);
        sanitized = SelfClosingDangerousRegex.Replace(sanitized, string.Empty);

        // Strip inline on* handlers (onclick, onload, onerror, onmouseover, etc.)
        sanitized = OnEventRegex.Replace(sanitized, string.Empty);

        // Strip javascript: pseudo-protocols
        sanitized = JavascriptHrefRegex.Replace(sanitized, "href=\"#\"");
        sanitized = JavascriptSrcRegex.Replace(sanitized, string.Empty);
        sanitized = DataExecutableRegex.Replace(sanitized, "href=\"#\"");

        return sanitized.Trim();
    }
}

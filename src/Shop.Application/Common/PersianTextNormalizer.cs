using System.Text;

namespace Shop.Application.Common;

/// <summary>
/// Utility for normalizing Persian and Arabic text in search queries and catalog content.
/// Handles character unifications (Kaf, Yeh, Teh Marbuta, Digits) and zero-width non-joiner (ZWNJ) variations.
/// </summary>
public static class PersianTextNormalizer
{
    private static readonly (char From, char To)[] CharReplacements =
    [
        ('\u064A', '\u06CC'), // Arabic Yeh (ي) -> Persian Yeh (ی)
        ('\u0649', '\u06CC'), // Alef Maksura (ى) -> Persian Yeh (ی)
        ('\u0643', '\u06A9'), // Arabic Kaf (ك) -> Persian Kaf (ک)
        ('\u0629', '\u0647'), // Teh Marbuta (ة) -> Heh (ه)
        ('\u0660', '0'), ('\u0661', '1'), ('\u0662', '2'), ('\u0663', '3'), ('\u0664', '4'),
        ('\u0665', '5'), ('\u0666', '6'), ('\u0667', '7'), ('\u0668', '8'), ('\u0669', '9'), // Arabic digits
        ('\u06F0', '0'), ('\u06F1', '1'), ('\u06F2', '2'), ('\u06F3', '3'), ('\u06F4', '4'),
        ('\u06F5', '5'), ('\u06F6', '6'), ('\u06F7', '7'), ('\u06F8', '8'), ('\u06F9', '9')  // Persian digits
    ];

    public static string Normalize(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return string.Empty;
        }

        var sb = new StringBuilder(input.Trim());

        for (var i = 0; i < sb.Length; i++)
        {
            var c = sb[i];
            foreach (var (from, to) in CharReplacements)
            {
                if (c == from)
                {
                    sb[i] = to;
                    break;
                }
            }
        }

        var result = sb.ToString();

        // Collapse multiple spaces into single space
        while (result.Contains("  "))
        {
            result = result.Replace("  ", " ");
        }

        return result;
    }

    /// <summary>
    /// Generates distinct search variants for a query, covering space and half-space (ZWNJ) permutations.
    /// </summary>
    public static IReadOnlyList<string> GetSearchVariants(string? input)
    {
        var normalized = Normalize(input);
        if (string.IsNullOrWhiteSpace(normalized))
        {
            return Array.Empty<string>();
        }

        var variants = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { normalized };

        if (normalized.Contains('\u200C'))
        {
            variants.Add(normalized.Replace('\u200C', ' '));
            variants.Add(normalized.Replace("\u200C", ""));
        }

        if (normalized.Contains(' '))
        {
            variants.Add(normalized.Replace(' ', '\u200C'));
            variants.Add(normalized.Replace(" ", ""));
        }

        return variants.Where(v => !string.IsNullOrWhiteSpace(v)).Take(3).ToList();
    }
}

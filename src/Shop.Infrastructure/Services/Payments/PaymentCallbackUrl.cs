using System.Text;

namespace Shop.Infrastructure.Services.Payments;

internal static class PaymentCallbackUrl
{
    public static string AppendQuery(string url, params (string Key, string? Value)[] parameters)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return url;
        }

        var builder = new StringBuilder(url);
        var separator = url.EndsWith('?') || url.EndsWith('&')
            ? string.Empty
            : url.Contains('?') ? "&" : "?";

        foreach (var (key, value) in parameters)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                continue;
            }

            builder.Append(separator)
                .Append(Uri.EscapeDataString(key))
                .Append('=')
                .Append(Uri.EscapeDataString(value));
            separator = "&";
        }

        return builder.ToString();
    }
}

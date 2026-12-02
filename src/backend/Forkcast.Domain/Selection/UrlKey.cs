namespace Forkcast.Domain.Selection;

public static class UrlKey
{
    private const string WwwPrefix = "www.";

    public static string Create(Uri url)
    {
        if (!url.IsAbsoluteUri)
        {
            return url.OriginalString;
        }

        var host = url.Authority.StartsWith(WwwPrefix, StringComparison.Ordinal)
            ? url.Authority[WwwPrefix.Length..]
            : url.Authority;

        var query = string.Join('&', url.Query
            .TrimStart('?')
            .Split('&', StringSplitOptions.RemoveEmptyEntries)
            .Where(p => !p.StartsWith("utm_", StringComparison.OrdinalIgnoreCase)));

        return $"{host}{url.AbsolutePath.TrimEnd('/')}?{query}";
    }
}

namespace Forkcast.Domain;

internal static class TextNormalizer
{
    public static string Normalize(string value) =>
        string.Join(' ', value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    public static List<string> NormalizeAll(IEnumerable<string> values) =>
        values.Select(Normalize).Where(v => v.Length > 0).ToList();
}

using System.Globalization;
using System.Text;

namespace Forkcast.Domain;

internal static class TextMatcher
{
    private const int MinPrefixLength = 4;

    public static string Canonicalize(string text) => string.Join(' ', GetStems(text));

    public static bool ContainsWords(string text, string term)
    {
        var words = GetStems(text);
        var termWords = GetStems(term);

        return termWords.Count > 0
            && Enumerable.Range(0, Math.Max(0, words.Count - termWords.Count + 1))
                .Any(start => termWords.Index().All(t => WordMatches(words[start + t.Index], t.Item)));
    }

    public static bool ContainsSubstring(string text, string term)
    {
        var canonicalTerm = Canonicalize(term);
        return canonicalTerm.Length > 0
            && Canonicalize(text).Contains(canonicalTerm, StringComparison.Ordinal);
    }

    private static bool WordMatches(string word, string term) =>
        word == term || (term.Length >= MinPrefixLength && word.StartsWith(term, StringComparison.Ordinal));

    private static List<string> GetStems(string text)
    {
        var folded = new StringBuilder();
        foreach (var character in text.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark
                && character is not ('\'' or '\u2019'))
            {
                folded.Append(char.IsLetterOrDigit(character) ? char.ToLowerInvariant(character) : ' ');
            }
        }

        return folded.ToString()
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Select(Stem)
            .ToList();
    }

    private static string Stem(string word) => word switch
    {
        { Length: >= 5 } when word.EndsWith("ies") => word[..^2],
        { Length: >= 5 } when word.EndsWith("ie") => word[..^1],
        { Length: >= 5 } when word.EndsWith('y') && !"aeiou".Contains(word[^2]) => word[..^1] + "i",
        { Length: >= 5 } when word.EndsWith("oes") || word.EndsWith("ches") || word.EndsWith("shes") => word[..^2],
        { Length: >= 4 } when word.EndsWith('s') && !word.EndsWith("ss") && !word.EndsWith("us") => word[..^1],
        _ => word,
    };
}

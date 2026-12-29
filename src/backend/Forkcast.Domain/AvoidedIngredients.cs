using Forkcast.Domain.Questions;

namespace Forkcast.Domain;

internal sealed class AvoidedIngredients
{
    private readonly IReadOnlyList<string> _typed;
    private readonly IReadOnlyList<(string Typed, string Word)> _covered;

    public AvoidedIngredients(QuestionCatalog catalog, IReadOnlyList<string> typed, IReadOnlyList<string> wanted)
    {
        _typed = typed;
        _covered = typed
            .SelectMany(t => catalog.AlsoAvoided
                .Where(kind => TextMatcher.Canonicalize(kind.Key) == TextMatcher.Canonicalize(t))
                .SelectMany(kind => kind.Value)
                .Where(word => !wanted.Any(w => TextMatcher.ContainsWords(w, word)))
                .Select(word => (t, word)))
            .ToList();
    }

    public bool Excludes(AnswerOption option) =>
        option.MatchesAny(_typed)
        || _covered.Any(c => option.Terms.Any(term => TextMatcher.ContainsWords(term, c.Word)));

    public string? FindReason(IReadOnlyList<string> texts)
    {
        if (_typed.FirstOrDefault(t => texts.Any(text => TextMatcher.ContainsSubstring(text, t))) is { } typed)
        {
            return $"Mentions avoided ingredient \"{typed}\".";
        }

        return _covered
            .Where(c => texts.Any(text => TextMatcher.ContainsWords(text, c.Word)))
            .Select(c => $"Mentions \"{c.Word}\", covered by avoided ingredient \"{c.Typed}\".")
            .FirstOrDefault();
    }
}

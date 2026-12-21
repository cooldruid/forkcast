using Forkcast.Domain.Questions;

namespace Forkcast.Domain.Selection;

public sealed class CandidateValidator(QuestionCatalog catalog)
{
    public bool IsValid(Candidate candidate, Answers answers) => GetRejection(candidate, answers) is null;

    public string? GetRejection(Candidate candidate, Answers answers)
    {
        ArgumentNullException.ThrowIfNull(candidate);
        ArgumentNullException.ThrowIfNull(answers);

        var options = catalog.Questions
            .Select(q => q.GetSelectedOption(answers))
            .OfType<AnswerOption>()
            .ToList();

        if (GetMissingTerms(candidate, options, answers.GetWantedIngredients()) is { } terms)
        {
            return $"Mentions none of: {string.Join(", ", terms)}.";
        }

        if (GetTimeLimit(candidate, options) is { } maxMinutes)
        {
            return $"Takes {candidate.TotalTime!.Value.TotalMinutes:0} min, the limit is {maxMinutes}.";
        }

        if (GetUnwantedIngredient(candidate, answers) is { } unwanted)
        {
            return $"Mentions avoided ingredient \"{unwanted}\".";
        }

        return null;
    }

    private static List<string>? GetMissingTerms(
        Candidate candidate, List<AnswerOption> options, IReadOnlyList<string> wantedIngredients)
    {
        var terms = options
            .Where(o => o.MaxMinutes is null)
            .SelectMany(o => o.Terms)
            .Concat(wantedIngredients)
            .ToList();

        if (terms.Count == 0)
        {
            return null;
        }

        string[] texts =
        [
            candidate.Title,
            .. candidate.Cuisine ?? [],
            .. candidate.Category ?? [],
            .. candidate.Keywords ?? [],
        ];

        var isRelevant = terms.Any(term => texts.Any(text => TextMatcher.ContainsWords(text, term)))
            || wantedIngredients.Any(wanted => candidate.MentionsIngredient(wanted));

        return isRelevant ? null : terms;
    }

    private static int? GetTimeLimit(Candidate candidate, List<AnswerOption> options) =>
        candidate.TotalTime is not { } totalTime
            ? null
            : options
                .Select(o => o.MaxMinutes)
                .FirstOrDefault(maxMinutes => maxMinutes is { } limit && totalTime > TimeSpan.FromMinutes(limit));

    private static string? GetUnwantedIngredient(Candidate candidate, Answers answers)
    {
        string[] texts = [candidate.Title, .. candidate.Ingredients ?? []];

        return answers.NegativeIngredients.FirstOrDefault(unwanted =>
            texts.Any(text => TextMatcher.ContainsSubstring(text, unwanted)));
    }
}

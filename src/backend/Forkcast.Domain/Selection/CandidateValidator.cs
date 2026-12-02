using Forkcast.Domain.Questions;

namespace Forkcast.Domain.Selection;

public sealed class CandidateValidator(QuestionCatalog catalog)
{
    public bool IsValid(Candidate candidate, Answers answers)
    {
        ArgumentNullException.ThrowIfNull(candidate);
        ArgumentNullException.ThrowIfNull(answers);

        var options = catalog.Questions
            .Select(q => q.GetSelectedOption(answers))
            .OfType<AnswerOption>()
            .ToList();

        return IsRelevant(candidate, options, answers.GetWantedIngredients())
            && IsWithinTime(candidate, options)
            && HasNoUnwantedIngredient(candidate, answers);
    }

    private static bool IsRelevant(
        Candidate candidate, List<AnswerOption> options, IReadOnlyList<string> wantedIngredients)
    {
        var terms = options
            .Where(o => o.MaxMinutes is null)
            .SelectMany(o => o.Terms)
            .Concat(wantedIngredients)
            .ToList();

        if (terms.Count == 0)
        {
            return true;
        }

        string[] texts =
        [
            candidate.Title,
            .. candidate.Cuisine ?? [],
            .. candidate.Category ?? [],
            .. candidate.Keywords ?? [],
        ];

        return terms.Any(term => texts.Any(text => TextMatcher.ContainsWords(text, term)))
            || wantedIngredients.Any(wanted => candidate.MentionsIngredient(wanted));
    }

    private static bool IsWithinTime(Candidate candidate, List<AnswerOption> options) =>
        candidate.TotalTime is not { } totalTime
        || options.All(o => o.MaxMinutes is not { } maxMinutes || totalTime <= TimeSpan.FromMinutes(maxMinutes));

    private static bool HasNoUnwantedIngredient(Candidate candidate, Answers answers)
    {
        string[] texts = [candidate.Title, .. candidate.Ingredients ?? []];

        return !answers.NegativeIngredients.Any(unwanted =>
            texts.Any(text => TextMatcher.ContainsSubstring(text, unwanted)));
    }
}

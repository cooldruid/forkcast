using Forkcast.Domain.Quiz;

namespace Forkcast.Domain.Selection;

public sealed class CandidateSelector(
    CandidateValidator validator,
    CandidateRanker ranker,
    CandidateDeduplicator deduplicator,
    RelevanceScorer scorer,
    RecipeMatcher matcher,
    SelectionOptions options)
{
    private const double Tolerance = 1e-9;

    public IReadOnlyList<Candidate> Select(
        IEnumerable<Candidate> candidates,
        IReadOnlyDictionary<string, Answers> answersByQuery,
        Answers defaultAnswers,
        TasteBelief belief,
        IEnumerable<Uri> seenUrls,
        IReadOnlyList<string>? queryOrder = null)
    {
        var valid = candidates.Where(c => validator.IsValid(c, GetAnswers(c, answersByQuery, defaultAnswers)));
        var ranked = ranker.Rank(valid, defaultAnswers, belief, queryOrder);
        var wanted = defaultAnswers.GetWantedIngredients();
        var unique = deduplicator.Deduplicate(ranked, seenUrls)
            .Select(c => (
                Candidate: c,
                Wanted: wanted.Count(c.MentionsIngredient),
                Score: scorer.Score(c, belief),
                Limited: GetLimitedOptions(c, belief, wanted)))
            .ToList();

        return ApplyCardLimits(unique);
    }

    public string? GetRejection(
        Candidate candidate, IReadOnlyDictionary<string, Answers> answersByQuery, Answers defaultAnswers) =>
        validator.GetRejection(candidate, GetAnswers(candidate, answersByQuery, defaultAnswers));

    private static Answers GetAnswers(
        Candidate candidate, IReadOnlyDictionary<string, Answers> answersByQuery, Answers defaultAnswers) =>
        candidate.Query is { } query && answersByQuery.TryGetValue(query, out var answers) ? answers : defaultAnswers;

    private List<(string Dimension, string Option)> GetLimitedOptions(
        Candidate candidate, TasteBelief belief, IReadOnlyList<string> wanted) =>
        matcher.Match(candidate, belief)
            .Where(m => !m.Option.MatchesAny(wanted))
            .Select(m => (m.Dimension.Question.Id, m.Option.Id))
            .ToList();

    private List<Candidate> ApplyCardLimits(
        List<(Candidate Candidate, int Wanted, double Score, List<(string Dimension, string Option)> Limited)> remaining)
    {
        var queryCounts = new Dictionary<string, int>();
        var optionCounts = new Dictionary<(string Dimension, string Option), int>();
        var selected = new List<Candidate>();

        while (remaining.Count > 0 && selected.Count < options.BatchSize)
        {
            var mostWanted = remaining.TakeWhile(c => c.Wanted == remaining[0].Wanted).ToList();
            var underOptionLimit = mostWanted
                .Where(c => c.Limited.All(o => optionCounts.GetValueOrDefault(o) < options.MaxCardsPerOption))
                .ToList();
            var available = underOptionLimit.Count > 0 ? underOptionLimit : mostWanted;

            var next = available[0];
            var alternative = IsQueryFull(next.Candidate)
                ? available.FindIndex(c =>
                    !IsQueryFull(c.Candidate) && next.Score - c.Score <= options.VarietyTolerance + Tolerance)
                : -1;
            var pick = alternative < 0 ? next : available[alternative];

            remaining.Remove(pick);
            selected.Add(pick.Candidate);
            if (pick.Candidate.Query is { } query)
            {
                queryCounts[query] = queryCounts.GetValueOrDefault(query) + 1;
            }

            foreach (var option in pick.Limited)
            {
                optionCounts[option] = optionCounts.GetValueOrDefault(option) + 1;
            }
        }

        return selected;

        bool IsQueryFull(Candidate candidate) =>
            candidate.Query is { } query && queryCounts.GetValueOrDefault(query) >= options.MaxCardsPerQuery;
    }
}

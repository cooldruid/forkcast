using Forkcast.Domain.Quiz;

namespace Forkcast.Domain.Selection;

public sealed class CandidateSelector(
    CandidateValidator validator,
    CandidateRanker ranker,
    CandidateDeduplicator deduplicator,
    RelevanceScorer scorer,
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
            .Select(c => (Candidate: c, Wanted: wanted.Count(c.MentionsIngredient), Score: scorer.Score(c, belief)))
            .ToList();

        return LimitPerQuery(unique);
    }

    public string? GetRejection(
        Candidate candidate, IReadOnlyDictionary<string, Answers> answersByQuery, Answers defaultAnswers) =>
        validator.GetRejection(candidate, GetAnswers(candidate, answersByQuery, defaultAnswers));

    private static Answers GetAnswers(
        Candidate candidate, IReadOnlyDictionary<string, Answers> answersByQuery, Answers defaultAnswers) =>
        candidate.Query is { } query && answersByQuery.TryGetValue(query, out var answers) ? answers : defaultAnswers;

    private List<Candidate> LimitPerQuery(List<(Candidate Candidate, int Wanted, double Score)> remaining)
    {
        var counts = new Dictionary<string, int>();
        var selected = new List<Candidate>();

        while (remaining.Count > 0 && selected.Count < options.BatchSize)
        {
            var next = remaining[0];
            var pick = IsFull(next.Candidate)
                ? remaining.Skip(1).Cast<(Candidate Candidate, int Wanted, double Score)?>().FirstOrDefault(c =>
                    !IsFull(c!.Value.Candidate)
                    && c.Value.Wanted >= next.Wanted
                    && next.Score - c.Value.Score <= options.VarietyTolerance + Tolerance) ?? next
                : next;

            remaining.Remove(pick);
            selected.Add(pick.Candidate);
            if (pick.Candidate.Query is { } query)
            {
                counts[query] = counts.GetValueOrDefault(query) + 1;
            }
        }

        return selected;

        bool IsFull(Candidate candidate) =>
            candidate.Query is { } query && counts.GetValueOrDefault(query) >= options.MaxCardsPerQuery;
    }
}

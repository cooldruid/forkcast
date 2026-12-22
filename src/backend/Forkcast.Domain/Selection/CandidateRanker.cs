using Forkcast.Domain.Quiz;

namespace Forkcast.Domain.Selection;

public sealed class CandidateRanker(RelevanceScorer scorer)
{
    private const int ScoreDigits = 9;

    public IReadOnlyList<Candidate> Rank(
        IEnumerable<Candidate> candidates,
        Answers answers,
        TasteBelief belief,
        IReadOnlyList<string>? queryOrder = null)
    {
        ArgumentNullException.ThrowIfNull(candidates);
        ArgumentNullException.ThrowIfNull(answers);
        ArgumentNullException.ThrowIfNull(belief);

        var wanted = answers.GetWantedIngredients();
        var positions = (queryOrder ?? []).Distinct().Index().ToDictionary(q => q.Item, q => q.Index);

        return candidates
            .GroupBy(c => c.Query)
            .Select(g => (Position: GetPosition(g.Key), Candidates: g.OrderByDescending(c => wanted.Count(c.MentionsIngredient)).ToList()))
            .OrderBy(g => g.Position)
            .SelectMany((g, groupIndex) => g.Candidates.Select((c, rank) => (Candidate: c, Rank: rank, Group: groupIndex)))
            .OrderBy(c => c.Rank)
            .ThenBy(c => c.Group)
            .Select((c, turn) => (c.Candidate, Turn: turn))
            .OrderByDescending(c => wanted.Count(c.Candidate.MentionsIngredient))
            .ThenByDescending(c => Math.Round(scorer.Score(c.Candidate, belief), ScoreDigits))
            .ThenBy(c => c.Turn)
            .Select(c => c.Candidate)
            .ToList();

        int GetPosition(string? query) =>
            query is not null && positions.TryGetValue(query, out var position) ? position : int.MaxValue;
    }
}

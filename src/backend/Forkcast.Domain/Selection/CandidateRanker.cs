namespace Forkcast.Domain.Selection;

public sealed class CandidateRanker
{
    public IReadOnlyList<Candidate> Rank(
        IEnumerable<Candidate> candidates, Answers answers, IReadOnlyList<string>? queryOrder = null)
    {
        ArgumentNullException.ThrowIfNull(candidates);
        ArgumentNullException.ThrowIfNull(answers);

        var wanted = answers.GetWantedIngredients();
        var positions = (queryOrder ?? []).Distinct().Index().ToDictionary(q => q.Item, q => q.Index);

        return candidates
            .GroupBy(c => c.Query)
            .Select(g => (Position: GetPosition(g.Key), Candidates: g.OrderByDescending(c => wanted.Count(c.MentionsIngredient)).ToList()))
            .OrderBy(g => g.Position)
            .SelectMany((g, groupIndex) => g.Candidates.Select((c, rank) => (Candidate: c, Rank: rank, Group: groupIndex)))
            .OrderBy(c => c.Rank)
            .ThenBy(c => c.Group)
            .Select(c => c.Candidate)
            .ToList();

        int GetPosition(string? query) =>
            query is not null && positions.TryGetValue(query, out var position) ? position : int.MaxValue;
    }
}

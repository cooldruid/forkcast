namespace Forkcast.Domain.Selection;

public sealed class CandidateRanker
{
    public IReadOnlyList<Candidate> Rank(IEnumerable<Candidate> candidates, Answers answers)
    {
        ArgumentNullException.ThrowIfNull(candidates);
        ArgumentNullException.ThrowIfNull(answers);

        var wanted = answers.GetWantedIngredients();

        return candidates
            .OrderByDescending(c => wanted.Count(c.MentionsIngredient))
            .ToList();
    }
}

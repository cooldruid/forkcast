using Forkcast.Domain.Queries;
using Forkcast.Domain.Questions;
using Forkcast.Domain.Quiz;
using Forkcast.Domain.Selection;

namespace Forkcast.Domain.Batches;

public sealed class BatchService(
    BeliefCalculator calculator,
    QueryPlanner planner,
    IRecipeSource source,
    CandidateSelector selector,
    SelectionOptions options)
{
    public async Task<Batch> FindAsync(
        Evidence evidence,
        IReadOnlyCollection<Uri> seenUrls,
        int seed,
        int round,
        CancellationToken cancellationToken = default)
    {
        var belief = calculator.Calculate(evidence);
        var plan = planner.Plan(belief, evidence, seed, round);
        var mostLikely = belief.MostLikely().Selections;
        var defaultAnswers = evidence.ToAnswers(mostLikely);

        var searched = new Dictionary<string, PlannedQuery>();
        var excluded = new List<Uri>(seenUrls);
        var found = new List<Candidate>();
        IReadOnlyList<Candidate> selected = [];

        foreach (var queries in plan.Fallbacks.Select(f => (IReadOnlyList<PlannedQuery>)[f]).Prepend(plan.Queries))
        {
            foreach (var query in queries)
            {
                searched.TryAdd(query.Text, query);
            }

            var candidates = await source.SearchAsync([.. queries.Select(q => q.Text)], excluded, cancellationToken);
            found.AddRange(candidates);
            excluded.AddRange(candidates.Select(c => c.Url));

            var answersByQuery = searched.ToDictionary(s => s.Key, s => s.Value.Answers);
            selected = selector.Select(found, answersByQuery, defaultAnswers, seenUrls);
            if (selected.Count >= options.MinResults)
            {
                break;
            }
        }

        return new Batch
        {
            Cards = [.. selected.Select(c => new BatchCard(c, ToIds(GetSelections(c, searched) ?? mostLikely)))],
        };
    }

    private static IReadOnlyDictionary<string, AnswerOption>? GetSelections(
        Candidate candidate, Dictionary<string, PlannedQuery> searched) =>
        candidate.Query is { } query && searched.TryGetValue(query, out var planned) ? planned.Selections : null;

    private static Dictionary<string, string> ToIds(IReadOnlyDictionary<string, AnswerOption> selections) =>
        selections.ToDictionary(s => s.Key, s => s.Value.Id);
}

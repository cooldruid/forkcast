using Forkcast.Domain.Diagnostics;
using Forkcast.Domain.Queries;
using Forkcast.Domain.Questions;
using Forkcast.Domain.Quiz;
using Forkcast.Domain.Selection;

namespace Forkcast.Domain.Batches;

public sealed class BatchService(
    BeliefCalculator calculator,
    TasteCalculator tasteCalculator,
    QuizStatusCalculator statusCalculator,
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
        var tasteBelief = tasteCalculator.Calculate(evidence);
        var plan = planner.Plan(belief, evidence, seed, round);
        var mostLikely = belief.MostLikely().Selections;
        var defaultAnswers = evidence.ToAnswers(mostLikely);

        string[] queryOrder = [.. plan.Queries.Concat(plan.Fallbacks).Select(q => q.Text)];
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
            selected = selector.Select(found, answersByQuery, defaultAnswers, seenUrls, queryOrder);
            if (selected.Count >= options.MinResults)
            {
                break;
            }
        }

        var finalAnswers = searched.ToDictionary(s => s.Key, s => s.Value.Answers);
        var selectedSet = selected.ToHashSet(ReferenceEqualityComparer.Instance);

        return new Batch
        {
            Cards = [.. selected.Select(c => new BatchCard(c, ToIds(GetSelections(c, searched) ?? mostLikely)))],
            Trace = new BatchTrace(
                BeliefTrace.From(tasteBelief, statusCalculator.Calculate(evidence, tasteBelief)),
                [
                    .. plan.Queries.Select(q => TraceQuery(q, false)),
                    .. plan.Fallbacks.Select(q => TraceQuery(q, true)),
                ],
                [.. found.Select(TraceCandidate)]),
        };

        QueryTrace TraceQuery(PlannedQuery query, bool isFallback)
        {
            var fromQuery = found.Where(c => c.Query == query.Text).ToList();
            return new QueryTrace(
                query.Text,
                ToIds(query.Selections),
                query.Weight,
                isFallback,
                searched.ContainsKey(query.Text),
                fromQuery.Count,
                fromQuery.Count(c => selector.GetRejection(c, finalAnswers, defaultAnswers) is null),
                fromQuery.Count(selectedSet.Contains));
        }

        CandidateTrace TraceCandidate(Candidate candidate)
        {
            var rejection = selector.GetRejection(candidate, finalAnswers, defaultAnswers);
            var (outcome, reason) = selectedSet.Contains(candidate) ? (CandidateOutcomes.Selected, null)
                : rejection is not null ? (CandidateOutcomes.Rejected, rejection)
                : (CandidateOutcomes.Dropped, "Duplicate, already seen, or past the batch size.");

            return new CandidateTrace(candidate.Title, candidate.Url, candidate.Query, outcome, reason);
        }
    }

    private static IReadOnlyDictionary<string, AnswerOption>? GetSelections(
        Candidate candidate, Dictionary<string, PlannedQuery> searched) =>
        candidate.Query is { } query && searched.TryGetValue(query, out var planned) ? planned.Selections : null;

    private static Dictionary<string, string> ToIds(IReadOnlyDictionary<string, AnswerOption> selections) =>
        selections.ToDictionary(s => s.Key, s => s.Value.Id);
}

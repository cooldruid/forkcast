using Forkcast.Domain.Diagnostics;
using Forkcast.Domain.Queries;
using Forkcast.Domain.Questions;
using Forkcast.Domain.Quiz;
using Forkcast.Domain.Selection;

namespace Forkcast.Domain.Batches;

public sealed class BatchService(
    TasteCalculator tasteCalculator,
    QuizStatusCalculator statusCalculator,
    QueryPlanner planner,
    RecipeMatcher matcher,
    RelevanceScorer scorer,
    IRecipeSource source,
    CandidateSelector selector,
    SelectionOptions options)
{
    public async Task<Batch> FindAsync(
        Evidence evidence,
        IReadOnlyList<string> baseTerms,
        IReadOnlyCollection<Uri> seenUrls,
        int seed,
        int round,
        CancellationToken cancellationToken = default)
    {
        var tasteBelief = tasteCalculator.Calculate(evidence);
        var plan = planner.Plan(tasteBelief, evidence, baseTerms, seed, round);
        var mostLikely = plan.Queries[0].Selections;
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
            selected = selector.Select(found, answersByQuery, defaultAnswers, tasteBelief, seenUrls, queryOrder);
            if (selected.Count >= options.MinResults)
            {
                break;
            }
        }

        var finalAnswers = searched.ToDictionary(s => s.Key, s => s.Value.Answers);
        var selectedSet = selected.ToHashSet(ReferenceEqualityComparer.Instance);

        return new Batch
        {
            Cards = [.. selected.Select(c => new BatchCard(c, GetCardSelections(c)))],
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
                : (CandidateOutcomes.Dropped, "Duplicate, already seen, or past the batch size or per-query limit.");

            return new CandidateTrace(
                candidate.Title,
                candidate.Url,
                candidate.Query,
                outcome,
                reason,
                scorer.Score(candidate, tasteBelief),
                matcher.Match(candidate, tasteBelief).ToDictionary(m => m.Dimension.Question.Id, m => m.Option.Id));
        }

        Dictionary<string, string> GetCardSelections(Candidate candidate)
        {
            var fallback = GetSelections(candidate, searched) ?? mostLikely;
            var matches = matcher.Match(candidate, tasteBelief);
            if (matches.Count == 0)
            {
                return ToIds(fallback);
            }

            var selections = matches.ToDictionary(m => m.Dimension.Question.Id, m => m.Option.Id);
            foreach (var (id, option) in fallback)
            {
                if (tasteBelief.Dimensions.TryGetValue(id, out var dimension) && !dimension.Question.IsRelevance)
                {
                    selections[id] = option.Id;
                }
            }

            return selections;
        }
    }

    private static IReadOnlyDictionary<string, AnswerOption>? GetSelections(
        Candidate candidate, Dictionary<string, PlannedQuery> searched) =>
        candidate.Query is { } query && searched.TryGetValue(query, out var planned) ? planned.Selections : null;

    private static Dictionary<string, string> ToIds(IReadOnlyDictionary<string, AnswerOption> selections) =>
        selections.ToDictionary(s => s.Key, s => s.Value.Id);
}

using Forkcast.Domain.Questions;
using Forkcast.Domain.Quiz;

namespace Forkcast.Domain.Queries;

public sealed class QueryPlanner(QuestionCatalog catalog, QueryBuilder queryBuilder, QuizOptions options)
{
    private const int SeedMultiplier = 1_000_003;

    public BatchPlan Plan(Belief belief, Evidence evidence, int seed, int round)
    {
        ArgumentNullException.ThrowIfNull(belief);
        ArgumentNullException.ThrowIfNull(evidence);

        var random = new Random(unchecked(seed * SeedMultiplier + round));

        var mostLikely = belief.MostLikely();
        var queries = belief.Hypotheses
            .Select((hypothesis, i) => (Hypothesis: hypothesis, Weight: belief.Weights[i], Key: random.NextDouble()))
            .Where(h => h.Weight > 0 && h.Hypothesis != mostLikely)
            .Select(h => h with { Key = Math.Log(h.Key) / Math.Pow(h.Weight, options.PlanSharpness) })
            .OrderByDescending(h => h.Key)
            .Take(options.QueriesPerBatch - 1)
            .Prepend((Hypothesis: mostLikely, Weight: belief.Weights.Max(), Key: 0))
            .OrderByDescending(h => h.Weight)
            .Select(h => CreateQuery(h.Hypothesis.Selections, evidence, h.Weight))
            .DistinctBy(q => q.Text, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var texts = queries.Select(q => q.Text).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var fallbacks = GetFallbacks(mostLikely, evidence, belief.Weights.Max())
            .Where(q => texts.Add(q.Text))
            .ToList();

        return new BatchPlan { Queries = queries, Fallbacks = fallbacks };
    }

    private IEnumerable<PlannedQuery> GetFallbacks(Hypothesis hypothesis, Evidence evidence, double weight)
    {
        var remaining = new Dictionary<string, AnswerOption>(hypothesis.Selections);
        var hasIngredients = evidence.GetWantedIngredients().Count > 0;

        foreach (var question in catalog.Questions.Where(q => remaining.ContainsKey(q.Id)).OrderBy(q => q.DropOrder))
        {
            remaining.Remove(question.Id);
            if (remaining.Count == 0 && !hasIngredients)
            {
                yield break;
            }

            yield return CreateQuery(new Dictionary<string, AnswerOption>(remaining), evidence, weight);
        }
    }

    private PlannedQuery CreateQuery(
        IReadOnlyDictionary<string, AnswerOption> selections, Evidence evidence, double weight)
    {
        var answers = evidence.ToAnswers(selections);
        return new PlannedQuery(queryBuilder.Build(answers).Variants[0], answers, selections, weight);
    }
}

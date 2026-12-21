using Forkcast.Domain.Questions;
using Forkcast.Domain.Quiz;

namespace Forkcast.Domain.Diagnostics;

public sealed record BeliefTrace(
    int HypothesisCount,
    double Entropy,
    double CoveredMass,
    double Confidence,
    IReadOnlyList<QueryMass> ConfidentQueries,
    IReadOnlyList<QueryMass> TopQueries,
    IReadOnlyList<WeightedHypothesis> TopHypotheses,
    IReadOnlyList<DimensionMarginals> Marginals)
{
    public const string AnyOption = "any";

    private const int TopCount = 10;

    public static BeliefTrace From(Belief belief, QuestionCatalog catalog, int confidentQueries, double stopMass)
    {
        ArgumentNullException.ThrowIfNull(belief);
        ArgumentNullException.ThrowIfNull(catalog);

        var confident = belief.CoverQueries(confidentQueries);

        return new BeliefTrace(
            belief.Weights.Count(w => w > 0),
            belief.Entropy(),
            confident.Sum(q => q.Mass),
            confident.Sum(q => Math.Min(q.Mass, stopMass / confidentQueries)),
            confident,
            belief.TopQueries(TopCount),
            [.. belief.Hypotheses
                .Select((h, i) => new WeightedHypothesis(
                    h.Selections.ToDictionary(s => s.Key, s => s.Value.Id), belief.Weights[i]))
                .Where(h => h.Weight > 0)
                .OrderByDescending(h => h.Weight)
                .Take(TopCount)],
            [.. catalog.Questions.Select(q => GetMarginals(belief, q))]);
    }

    private static DimensionMarginals GetMarginals(Belief belief, Question question)
    {
        var options = question.Options
            .Select(o => new OptionProbability(o.Id, belief.Marginal(question.Id, o.Id)))
            .ToList();
        var any = 1 - options.Sum(o => o.Probability);

        return new DimensionMarginals(
            question.Id,
            [.. options.Append(new OptionProbability(AnyOption, Math.Max(0, any))).OrderByDescending(o => o.Probability)]);
    }
}

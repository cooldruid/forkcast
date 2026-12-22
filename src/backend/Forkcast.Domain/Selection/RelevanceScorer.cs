using Forkcast.Domain.Quiz;

namespace Forkcast.Domain.Selection;

public sealed class RelevanceScorer(RecipeMatcher matcher)
{
    private const double Tolerance = 1e-9;

    public double Score(Candidate candidate, TasteBelief belief)
    {
        ArgumentNullException.ThrowIfNull(candidate);
        ArgumentNullException.ThrowIfNull(belief);

        var matches = matcher.Match(candidate, belief).ToDictionary(m => m.Dimension.Question.Id);
        var dimensions = belief.Dimensions.Values.Where(d => d.Question.IsRelevance).ToList();
        var totalImportance = dimensions.Sum(GetImportance);

        if (totalImportance < Tolerance)
        {
            return 0;
        }

        var matched = dimensions
            .Sum(d => GetImportance(d) * GetMatch(d, matches.GetValueOrDefault(d.Question.Id)));

        return Math.Clamp(matched / totalImportance, 0, 1);
    }

    private static double GetImportance(DimensionBelief dimension) =>
        dimension.Certainty() * (1 - dimension.AnyProbability);

    private static double GetMatch(DimensionBelief dimension, RecipeMatch? match)
    {
        var unmatched = dimension.AnyProbability;
        var value = match is null ? unmatched : match.FromIngredients ? Math.Max(match.Strength, unmatched) : match.Strength;

        return value / dimension.Weights.Max();
    }
}

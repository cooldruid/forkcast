using Forkcast.Domain.Quiz;

namespace Forkcast.Domain.Selection;

public sealed class RecipeMatcher
{
    private const double IngredientCredit = 0.5;

    public IReadOnlyList<RecipeMatch> Match(Candidate candidate, TasteBelief belief)
    {
        ArgumentNullException.ThrowIfNull(candidate);
        ArgumentNullException.ThrowIfNull(belief);

        return [.. belief.Dimensions.Values
            .Where(d => d.Question.IsRelevance)
            .Select(d => MatchDimension(candidate, d))
            .OfType<RecipeMatch>()];
    }

    private static RecipeMatch? MatchDimension(Candidate candidate, DimensionBelief dimension)
    {
        return Find(candidate.TitleDescribes, 1, false)
            ?? Find(candidate.TagsDescribe, 1, false)
            ?? (dimension.Question.MatchIngredients ? Find(candidate.HasIngredient, IngredientCredit, true) : null);

        RecipeMatch? Find(Func<string, bool> mentions, double credit, bool fromIngredients)
        {
            RecipeMatch? best = null;

            for (var i = 0; i < dimension.Values.Count; i++)
            {
                if (dimension.Values[i] is not { } option || dimension.Weights[i] <= 0 || !option.Terms.Any(mentions))
                {
                    continue;
                }

                var strength = dimension.Weights[i] * credit;
                if (strength > (best?.Strength ?? 0))
                {
                    best = new RecipeMatch(dimension, option, strength, fromIngredients);
                }
            }

            return best;
        }
    }
}

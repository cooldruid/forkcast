using Forkcast.Domain.Questions;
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
        RecipeMatch? best = null;

        for (var i = 0; i < dimension.Values.Count; i++)
        {
            if (dimension.Values[i] is not { } option || dimension.Weights[i] <= 0)
            {
                continue;
            }

            var credit = GetCredit(candidate, dimension.Question, option);
            var strength = dimension.Weights[i] * credit;
            if (strength > (best?.Strength ?? 0))
            {
                best = new RecipeMatch(dimension, option, strength, credit < 1);
            }
        }

        return best;
    }

    private static double GetCredit(Candidate candidate, Question question, AnswerOption option)
    {
        if (option.Terms.Any(candidate.Describes))
        {
            return 1;
        }

        return question.MatchIngredients && option.Terms.Any(candidate.HasIngredient) ? IngredientCredit : 0;
    }
}

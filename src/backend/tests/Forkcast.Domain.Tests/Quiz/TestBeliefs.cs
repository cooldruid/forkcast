using Forkcast.Domain.Questions;
using Forkcast.Domain.Quiz;

namespace Forkcast.Domain.Tests.Quiz;

internal static class TestBeliefs
{
    public static TasteBelief Empty => new(new Dictionary<string, DimensionBelief>());

    public static TasteBelief Create(QuestionCatalog catalog, Dictionary<string, double[]>? weights = null) =>
        new(catalog.Questions.ToDictionary(q => q.Id, q => CreateDimension(q, weights)));

    private static DimensionBelief CreateDimension(Question question, Dictionary<string, double[]>? weights)
    {
        IReadOnlyList<AnswerOption?> values = question.AnyPrior is null
            ? [.. question.Options]
            : [.. question.Options, null];
        double[] dimensionWeights = weights is not null && weights.TryGetValue(question.Id, out var given)
            ? given
            : [.. values.Select(_ => 1.0)];

        return new DimensionBelief(question, values, dimensionWeights, dimensionWeights);
    }
}

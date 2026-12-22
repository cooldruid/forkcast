using Forkcast.Domain.Quiz;

namespace Forkcast.Domain.Diagnostics;

public sealed record BeliefTrace(IReadOnlyList<DimensionMarginals> Marginals)
{
    public const string AnyOption = "any";

    public static BeliefTrace From(TasteBelief belief, QuizStatus status)
    {
        ArgumentNullException.ThrowIfNull(belief);
        ArgumentNullException.ThrowIfNull(status);

        return new BeliefTrace([.. status.Dimensions.Select(d => GetMarginals(belief[d.Dimension.Id], d))]);
    }

    private static DimensionMarginals GetMarginals(DimensionBelief belief, DimensionStatus status) =>
        new(
            status.Dimension.Id,
            status.ShortlistMass,
            status.IsRelevance,
            status.IsSettled,
            status.QuestionsAsked,
            [.. belief.Values
                .Select((value, i) => new OptionProbability(value?.Id ?? AnyOption, belief.Weights[i]))
                .OrderByDescending(o => o.Probability)]);
}

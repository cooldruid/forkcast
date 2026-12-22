namespace Forkcast.Domain.Diagnostics;

public sealed record DimensionMarginals(
    string Dimension,
    double ShortlistMass,
    bool IsRelevance,
    bool IsSettled,
    int QuestionsAsked,
    IReadOnlyList<OptionProbability> Options);

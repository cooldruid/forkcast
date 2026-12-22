namespace Forkcast.Domain.Quiz;

public sealed class TasteBelief(IReadOnlyDictionary<string, DimensionBelief> dimensions)
{
    public IReadOnlyDictionary<string, DimensionBelief> Dimensions { get; } = dimensions;

    public DimensionBelief this[string questionId] => Dimensions[questionId];
}

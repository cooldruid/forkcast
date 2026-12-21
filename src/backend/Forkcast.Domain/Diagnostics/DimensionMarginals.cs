namespace Forkcast.Domain.Diagnostics;

public sealed record DimensionMarginals(string Dimension, IReadOnlyList<OptionProbability> Options);

namespace Forkcast.Domain.Diagnostics;

public sealed record WeightedHypothesis(IReadOnlyDictionary<string, string> Selections, double Weight);

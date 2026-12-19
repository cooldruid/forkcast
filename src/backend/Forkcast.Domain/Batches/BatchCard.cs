namespace Forkcast.Domain.Batches;

public sealed record BatchCard(Candidate Candidate, IReadOnlyDictionary<string, string> Selections);

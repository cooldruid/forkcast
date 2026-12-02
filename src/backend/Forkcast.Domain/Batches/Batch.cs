using Forkcast.Domain.Questions;

namespace Forkcast.Domain.Batches;

public sealed record Batch
{
    public required IReadOnlyList<Candidate> Candidates { get; init; }
    public required IReadOnlyList<RandomPick> RandomPicks { get; init; }
}

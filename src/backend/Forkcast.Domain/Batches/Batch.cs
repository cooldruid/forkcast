namespace Forkcast.Domain.Batches;

public sealed record Batch
{
    public required IReadOnlyList<BatchCard> Cards { get; init; }
}

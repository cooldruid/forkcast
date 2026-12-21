using Forkcast.Domain.Diagnostics;

namespace Forkcast.Domain.Batches;

public sealed record Batch
{
    public required IReadOnlyList<BatchCard> Cards { get; init; }
    public BatchTrace? Trace { get; init; }
}

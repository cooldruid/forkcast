namespace Forkcast.Domain.Selection;

public sealed record SelectionOptions
{
    public int BatchSize { get; init; } = 10;
    public int MinResults { get; init; } = 5;
}

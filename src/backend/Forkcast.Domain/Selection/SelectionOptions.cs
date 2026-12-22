namespace Forkcast.Domain.Selection;

public sealed record SelectionOptions
{
    public int BatchSize { get; init; } = 10;
    public int MinResults { get; init; } = 5;
    public int MaxCardsPerQuery { get; init; } = 4;

    public IReadOnlyList<string> GetErrors() =>
        MaxCardsPerQuery > 0 ? [] : [$"{nameof(MaxCardsPerQuery)} must be positive."];
}

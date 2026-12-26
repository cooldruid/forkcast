namespace Forkcast.Domain.Selection;

public sealed record SelectionOptions
{
    public int BatchSize { get; init; } = 10;
    public int MinResults { get; init; } = 5;
    public int MaxCardsPerQuery { get; init; } = 4;
    public int MaxCardsPerOption { get; init; } = 5;
    public double VarietyTolerance { get; init; } = 0.15;

    public IReadOnlyList<string> GetErrors()
    {
        var errors = new List<string>();

        if (MaxCardsPerQuery <= 0)
        {
            errors.Add($"{nameof(MaxCardsPerQuery)} must be positive.");
        }

        if (MaxCardsPerOption <= 0)
        {
            errors.Add($"{nameof(MaxCardsPerOption)} must be positive.");
        }

        if (VarietyTolerance is < 0 or > 1)
        {
            errors.Add($"{nameof(VarietyTolerance)} must be in [0, 1].");
        }

        return errors;
    }
}

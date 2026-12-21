namespace Forkcast.Domain;

public sealed record Answers
{
    public IReadOnlyDictionary<string, string?> Selections { get; init; } = new Dictionary<string, string?>();
    public IReadOnlyList<string> PositiveIngredients { get; init; } = [];
    public IReadOnlyList<string> NegativeIngredients { get; init; } = [];
    public IReadOnlyList<string> RejectedOptions { get; init; } = [];

    public IReadOnlyList<string> GetWantedIngredients() =>
        TextNormalizer.NormalizeAll(PositiveIngredients)
            .Except(TextNormalizer.NormalizeAll(NegativeIngredients), StringComparer.OrdinalIgnoreCase)
            .ToList();
}

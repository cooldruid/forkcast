namespace Forkcast.Domain.Questions;

public sealed record AnswerOption
{
    public required string Id { get; init; }
    public required string Label { get; init; }
    public string? Text { get; init; }
    public required IReadOnlyList<string> Terms { get; init; }
    public IReadOnlyList<string> NotFor { get; init; } = [];
    public IReadOnlyList<string> GoesWith { get; init; } = [];
    public int? MaxMinutes { get; init; }
    public double Prior { get; init; } = 1;
    public IReadOnlyDictionary<string, double> Traits { get; init; } = new Dictionary<string, double>();

    public bool MatchesAny(IEnumerable<string> ingredients) =>
        Terms.Any(term => ingredients.Any(ingredient =>
            term.Contains(ingredient, StringComparison.OrdinalIgnoreCase)
            || ingredient.Contains(term, StringComparison.OrdinalIgnoreCase)));
}

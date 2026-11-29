namespace Forkcast.Domain;

public enum RecipeSourceKind
{
    Web,
    Mealie,
}

public sealed record Candidate
{
    public required string Title { get; init; }
    public required Uri Url { get; init; }
    public required RecipeSourceKind Source { get; init; }

    public Uri? ImageUrl { get; init; }
    public TimeSpan? TotalTime { get; init; }
    public IReadOnlyList<string>? Ingredients { get; init; }
    public IReadOnlyList<string>? Cuisine { get; init; }
    public IReadOnlyList<string>? Category { get; init; }
    public IReadOnlyList<string>? Keywords { get; init; }
}

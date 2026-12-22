namespace Forkcast.Domain;

public sealed record Candidate
{
    public required string Title { get; init; }
    public required Uri Url { get; init; }

    public string? Query { get; init; }
    public Uri? ImageUrl { get; init; }
    public TimeSpan? TotalTime { get; init; }
    public IReadOnlyList<string>? Ingredients { get; init; }
    public IReadOnlyList<string>? Cuisine { get; init; }
    public IReadOnlyList<string>? Category { get; init; }
    public IReadOnlyList<string>? Keywords { get; init; }

    internal IReadOnlyList<string> GetDescriptions() =>
    [
        Title,
        .. Cuisine ?? [],
        .. Category ?? [],
        .. Keywords ?? [],
    ];

    private IEnumerable<string> GetTags() =>
    [
        .. Cuisine ?? [],
        .. Category ?? [],
        .. Keywords ?? [],
    ];

    internal bool Describes(string term) =>
        GetDescriptions().Any(text => TextMatcher.ContainsWords(text, term));

    internal bool TitleDescribes(string term) =>
        TextMatcher.ContainsWords(Title, term);

    internal bool TagsDescribe(string term) =>
        GetTags().Any(text => TextMatcher.ContainsWords(text, term));

    internal bool HasIngredient(string term) =>
        (Ingredients ?? []).Any(i => TextMatcher.ContainsWords(i, term));

    internal bool MentionsIngredient(string ingredient) =>
        TextMatcher.ContainsWords(Title, ingredient)
        || (Ingredients ?? []).Any(i => TextMatcher.ContainsWords(i, ingredient));
}

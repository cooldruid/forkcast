namespace Forkcast.Infrastructure.Search;

public sealed record SearchOptions
{
    public Uri BaseUrl { get; init; } = new("http://localhost:8091/");
    public int MaxPages { get; init; } = 40;
    public int MaxConcurrentFetches { get; init; } = 20;
    public int SearchTimeoutSeconds { get; init; } = 10;
    public int PageTimeoutSeconds { get; init; } = 5;
    public int MaxPageBytes { get; init; } = 5_000_000;
}

namespace Forkcast.Domain.Queries;

public sealed record QueryPlan
{
    public required IReadOnlyList<string> Variants { get; init; }
    public required IReadOnlyList<string> Fallbacks { get; init; }
}

namespace Forkcast.Domain.Queries;

public sealed record BatchPlan
{
    public required IReadOnlyList<PlannedQuery> Queries { get; init; }
    public required IReadOnlyList<PlannedQuery> Fallbacks { get; init; }
}

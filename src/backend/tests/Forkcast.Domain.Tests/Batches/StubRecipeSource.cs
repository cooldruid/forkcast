namespace Forkcast.Domain.Tests.Batches;

internal sealed class StubRecipeSource(Func<string, IEnumerable<Candidate>> search) : IRecipeSource
{
    public List<IReadOnlyList<string>> Queries { get; } = [];
    public List<IReadOnlyList<Uri>> Excluded { get; } = [];

    public Task<IReadOnlyList<Candidate>> SearchAsync(
        IReadOnlyList<string> queries,
        IReadOnlyCollection<Uri> excludedUrls,
        CancellationToken cancellationToken = default)
    {
        Queries.Add(queries);
        Excluded.Add([.. excludedUrls]);
        return Task.FromResult<IReadOnlyList<Candidate>>(
            [.. queries.SelectMany(q => search(q).Select(c => c with { Query = c.Query ?? q }))]);
    }
}

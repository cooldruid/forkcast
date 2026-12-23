using Forkcast.Domain;

namespace Forkcast.Api.Tests.Settings;

internal sealed class RecordingRecipeSource : IRecipeSource
{
    public List<string> Queries { get; } = [];

    public Task<IReadOnlyList<Candidate>> SearchAsync(
        IReadOnlyList<string> queries,
        IReadOnlyCollection<Uri> excludedUrls,
        CancellationToken cancellationToken = default)
    {
        Queries.AddRange(queries);
        return Task.FromResult<IReadOnlyList<Candidate>>([]);
    }
}

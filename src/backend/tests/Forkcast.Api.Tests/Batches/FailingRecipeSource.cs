using Forkcast.Domain;

namespace Forkcast.Api.Tests.Batches;

internal sealed class FailingRecipeSource(Exception exception) : IRecipeSource
{
    public Task<IReadOnlyList<Candidate>> SearchAsync(
        IReadOnlyList<string> queries,
        IReadOnlyCollection<Uri> excludedUrls,
        CancellationToken cancellationToken = default) =>
        Task.FromException<IReadOnlyList<Candidate>>(exception);
}

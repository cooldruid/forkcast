using Forkcast.Domain;

namespace Forkcast.Api.Tests.Batches;

internal sealed class StubRecipeSource : IRecipeSource
{
    public Task<IReadOnlyList<Candidate>> SearchAsync(
        IReadOnlyList<string> queries,
        IReadOnlyCollection<Uri> excludedUrls,
        CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Candidate>>(
        [
            new Candidate
            {
                Title = "Lentil Stew",
                Url = new Uri("https://www.example.com/lentil-stew"),
                ImageUrl = new Uri("https://example.com/stew.jpg"),
                TotalTime = TimeSpan.FromSeconds(90),
            },
            new Candidate { Title = "Lentil Curry", Url = new Uri("https://other.com/curry") },
        ]);
}

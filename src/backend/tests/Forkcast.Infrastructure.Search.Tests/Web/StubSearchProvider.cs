using Forkcast.Infrastructure.Search.Web;

namespace Forkcast.Infrastructure.Search.Tests.Web;

internal sealed class StubSearchProvider(Func<string, IEnumerable<string>> search, params string[] failedEngines)
    : ISearchProvider
{
    public Task<SearchResult> SearchAsync(string query, CancellationToken cancellationToken) =>
        Task.FromResult(new SearchResult([.. search(query).Select(u => new Uri(u))], failedEngines));
}

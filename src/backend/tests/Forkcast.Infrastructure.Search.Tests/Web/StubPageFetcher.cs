using System.Collections.Concurrent;
using Forkcast.Infrastructure.Search.Web;

namespace Forkcast.Infrastructure.Search.Tests.Web;

internal sealed class StubPageFetcher(Func<Uri, Task<FetchedPage?>> fetch) : IPageFetcher
{
    public ConcurrentBag<Uri> Requested { get; } = [];

    public Task<FetchedPage?> FetchAsync(Uri url, CancellationToken cancellationToken)
    {
        Requested.Add(url);
        return fetch(url);
    }
}

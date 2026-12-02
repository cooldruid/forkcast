namespace Forkcast.Infrastructure.Search.Web;

internal interface IPageFetcher
{
    Task<FetchedPage?> FetchAsync(Uri url, CancellationToken cancellationToken);
}

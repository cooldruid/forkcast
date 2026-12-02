namespace Forkcast.Infrastructure.Search.Web;

internal interface ISearchProvider
{
    Task<SearchResult> SearchAsync(string query, CancellationToken cancellationToken);
}

using Microsoft.Extensions.Logging;

namespace Forkcast.Infrastructure.Search.Web;

internal sealed class PageFetcher(HttpClient client, ILogger<PageFetcher> logger) : IPageFetcher
{
    public async Task<FetchedPage?> FetchAsync(Uri url, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await client.GetAsync(url, cancellationToken);
            if (!response.IsSuccessStatusCode || !IsHtml(response))
            {
                logger.LogInformation(
                    "Skipped {Url}: {Status} {ContentType}",
                    url, (int)response.StatusCode, response.Content.Headers.ContentType?.MediaType);
                return null;
            }

            var html = await response.Content.ReadAsStringAsync(cancellationToken);
            return new FetchedPage(response.RequestMessage?.RequestUri ?? url, html);
        }
        catch (Exception e) when (e is HttpRequestException or InvalidOperationException
            || (e is OperationCanceledException && !cancellationToken.IsCancellationRequested))
        {
            logger.LogInformation("Skipped {Url}: {Reason}", url, e.Message);
            return null;
        }
    }

    private static bool IsHtml(HttpResponseMessage response) =>
        response.Content.Headers.ContentType?.MediaType is "text/html" or "application/xhtml+xml";
}

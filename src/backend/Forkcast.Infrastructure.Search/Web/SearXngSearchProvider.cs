using System.Net.Http.Json;
using System.Text.Json;
using Forkcast.Domain;

namespace Forkcast.Infrastructure.Search.Web;

internal sealed class SearXngSearchProvider(HttpClient client) : ISearchProvider
{
    public async Task<SearchResult> SearchAsync(string query, CancellationToken cancellationToken)
    {
        var response = await GetAsync(query, cancellationToken);
        if (response?.Results is not { } results)
        {
            throw new RecipeSearchException($"SearXNG returned no result list for '{query}'.");
        }

        var urls = results
            .Select(r => Uri.TryCreate(r?.Url, UriKind.Absolute, out var url) ? url : null)
            .OfType<Uri>()
            .Where(u => u.Scheme == Uri.UriSchemeHttp || u.Scheme == Uri.UriSchemeHttps)
            .Distinct()
            .ToList();

        return new SearchResult(urls, [.. (response.UnresponsiveEngines ?? []).Select(e => e.ToString())]);
    }

    private async Task<SearXngResponse?> GetAsync(string query, CancellationToken cancellationToken)
    {
        try
        {
            return await client.GetFromJsonAsync<SearXngResponse>(
                $"search?q={Uri.EscapeDataString(query)}&format=json", cancellationToken);
        }
        catch (Exception e) when (e is HttpRequestException or JsonException
            || (e is OperationCanceledException && !cancellationToken.IsCancellationRequested))
        {
            throw new RecipeSearchException($"SearXNG request failed for '{query}'.", e);
        }
    }
}

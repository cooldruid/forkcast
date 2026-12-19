using Forkcast.Domain;
using Forkcast.Domain.Selection;

namespace Forkcast.Infrastructure.Search.Web;

internal sealed class WebRecipeSource(
    ISearchProvider searchProvider,
    IPageFetcher pageFetcher,
    JsonLdRecipeExtractor extractor,
    SearchOptions options) : IRecipeSource
{
    public async Task<IReadOnlyList<Candidate>> SearchAsync(
        IReadOnlyList<string> queries,
        IReadOnlyCollection<Uri> excludedUrls,
        CancellationToken cancellationToken = default)
    {
        var excluded = excludedUrls.Select(UrlKey.Create).ToHashSet();
        var results = await Task.WhenAll(queries.Select(q => searchProvider.SearchAsync(q, cancellationToken)));

        ThrowIfEnginesFailed(results);

        var urls = results
            .SelectMany((result, query) => result.Urls.Index().Select(url => (url.Index, Url: url.Item, Query: queries[query])))
            .OrderBy(result => result.Index)
            .Where(result => !excluded.Contains(UrlKey.Create(result.Url)))
            .DistinctBy(result => UrlKey.Create(result.Url))
            .Take(options.MaxPages)
            .ToList();

        var candidates = new Candidate?[urls.Count];

        await Parallel.ForEachAsync(
            urls.Index(),
            new ParallelOptions
            {
                MaxDegreeOfParallelism = options.MaxConcurrentFetches,
                CancellationToken = cancellationToken,
            },
            async (item, token) =>
            {
                var page = await pageFetcher.FetchAsync(item.Item.Url, token);
                var candidate = page is null ? null : extractor.Extract(page.Html, page.Url);
                candidates[item.Index] = candidate is null ? null : candidate with { Query = item.Item.Query };
            });

        return candidates
            .OfType<Candidate>()
            .Where(IsSingleRecipe)
            .ToList();
    }

    private static void ThrowIfEnginesFailed(SearchResult[] results)
    {
        var failed = results.SelectMany(r => r.UnresponsiveEngines).Distinct().ToList();

        if (failed.Count > 0 && results.All(r => r.Urls.Count == 0))
        {
            throw new RecipeSearchException($"No results because engines failed: {string.Join(", ", failed)}.");
        }
    }

    private static bool IsSingleRecipe(Candidate candidate) =>
        candidate.TotalTime is not null || candidate.Ingredients?.Count >= 2;
}

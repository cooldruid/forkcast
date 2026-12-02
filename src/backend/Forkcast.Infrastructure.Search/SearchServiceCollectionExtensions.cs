using System.Net;
using Forkcast.Domain;
using Forkcast.Infrastructure.Search.Web;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Forkcast.Infrastructure.Search;

public static class SearchServiceCollectionExtensions
{
    public static IServiceCollection AddRecipeSearch(this IServiceCollection services, IConfiguration configuration)
    {
        var options = configuration.Get<SearchOptions>() ?? new SearchOptions();
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(options.MaxPages);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(options.MaxConcurrentFetches);

        services.AddSingleton(options);
        services.AddSingleton<JsonLdRecipeExtractor>();
        services.AddTransient<IRecipeSource, WebRecipeSource>();

        services.AddHttpClient<ISearchProvider, SearXngSearchProvider>(client =>
        {
            client.BaseAddress = options.BaseUrl;
            client.Timeout = TimeSpan.FromSeconds(options.SearchTimeoutSeconds);
        });

        services.AddHttpClient<IPageFetcher, PageFetcher>(client =>
            {
                client.Timeout = TimeSpan.FromSeconds(options.PageTimeoutSeconds);
                client.MaxResponseContentBufferSize = options.MaxPageBytes;
                client.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (compatible; RecipeFetcher/1.0)");
                client.DefaultRequestHeaders.Accept.ParseAdd("text/html,application/xhtml+xml");
                client.DefaultRequestHeaders.AcceptLanguage.ParseAdd("en");
            })
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
            {
                AutomaticDecompression = DecompressionMethods.All,
                ConnectCallback = PublicNetworkConnector.ConnectAsync,
                MaxAutomaticRedirections = 5,
                UseCookies = false,
                UseProxy = false,
            });

        return services;
    }
}

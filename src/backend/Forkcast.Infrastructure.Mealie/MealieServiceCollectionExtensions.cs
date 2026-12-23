using Forkcast.Application.Mealie;
using Microsoft.Extensions.DependencyInjection;

namespace Forkcast.Infrastructure.Mealie;

public static class MealieServiceCollectionExtensions
{
    private const int MaxResponseBytes = 256 * 1024;

    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    public static IServiceCollection AddMealieClient(this IServiceCollection services)
    {
        services.AddHttpClient<IMealieClient, MealieClient>(client =>
            {
                client.Timeout = Timeout;
                client.MaxResponseContentBufferSize = MaxResponseBytes;
                client.DefaultRequestHeaders.Accept.ParseAdd("application/json");
            })
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
            {
                AllowAutoRedirect = false,
                UseCookies = false,
                UseProxy = false,
            })
            .RemoveAllLoggers();

        return services;
    }
}

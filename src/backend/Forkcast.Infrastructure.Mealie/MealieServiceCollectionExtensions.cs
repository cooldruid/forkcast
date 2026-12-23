using System.Net.Security;
using Forkcast.Application.Mealie;
using Microsoft.Extensions.DependencyInjection;

namespace Forkcast.Infrastructure.Mealie;

public static class MealieServiceCollectionExtensions
{
    private const int MaxResponseBytes = 256 * 1024;

    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    public static IServiceCollection AddMealieClient(this IServiceCollection services)
    {
        AddNamedClient(services, MealieClient.StrictClientName, CreateHandler);
        AddNamedClient(services, MealieClient.UntrustedCertificatesClientName, CreateUntrustedCertificatesHandler);
        services.AddTransient<IMealieClient, MealieClient>();

        return services;
    }

    private static void AddNamedClient(IServiceCollection services, string name, Func<SocketsHttpHandler> createHandler) =>
        services.AddHttpClient(name, client =>
            {
                client.Timeout = Timeout;
                client.MaxResponseContentBufferSize = MaxResponseBytes;
                client.DefaultRequestHeaders.Accept.ParseAdd("application/json");
            })
            .ConfigurePrimaryHttpMessageHandler(createHandler)
            .RemoveAllLoggers();

    private static SocketsHttpHandler CreateHandler() => new()
    {
        AllowAutoRedirect = false,
        UseCookies = false,
        UseProxy = false,
    };

    private static SocketsHttpHandler CreateUntrustedCertificatesHandler()
    {
        var handler = CreateHandler();
        handler.SslOptions = new SslClientAuthenticationOptions
        {
            RemoteCertificateValidationCallback = (_, _, _, _) => true,
        };
        return handler;
    }
}

using Forkcast.Application.Settings;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Forkcast.Infrastructure.Settings;

public static class SettingsServiceCollectionExtensions
{
    public static IServiceCollection AddSettingsStorage(
        this IServiceCollection services, IConfiguration configuration, string contentRootPath)
    {
        var options = configuration.Get<SettingsStorageOptions>() ?? new SettingsStorageOptions();
        ArgumentException.ThrowIfNullOrWhiteSpace(options.Path);

        services.AddSingleton(options with { Path = Path.GetFullPath(options.Path, contentRootPath) });
        services.AddSingleton<ISettingsStore, JsonSettingsStore>();

        return services;
    }
}

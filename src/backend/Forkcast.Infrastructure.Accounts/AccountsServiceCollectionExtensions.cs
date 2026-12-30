using Forkcast.Application.Accounts;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Forkcast.Infrastructure.Accounts;

public static class AccountsServiceCollectionExtensions
{
    public static IServiceCollection AddAccountStorage(
        this IServiceCollection services, IConfiguration configuration, string contentRootPath)
    {
        var options = configuration.Get<AccountStorageOptions>() ?? new AccountStorageOptions();
        ArgumentException.ThrowIfNullOrWhiteSpace(options.Path);

        services.AddSingleton(options with { Path = Path.GetFullPath(options.Path, contentRootPath) });
        services.AddSingleton<IAccountStore, JsonAccountStore>();
        services.AddSingleton<IPasswordHasher, AspNetPasswordHasher>();

        return services;
    }
}

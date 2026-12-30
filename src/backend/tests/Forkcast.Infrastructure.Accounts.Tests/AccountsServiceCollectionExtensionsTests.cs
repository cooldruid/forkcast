using Forkcast.Application.Accounts;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Forkcast.Infrastructure.Accounts.Tests;

public sealed class AccountsServiceCollectionExtensionsTests
{
    [Fact]
    public void AddAccountStorage_NoPathConfigured_UsesDataFolderUnderContentRoot()
    {
        // Arrange
        var configuration = new ConfigurationBuilder().Build();
        var contentRoot = Path.GetTempPath();

        // Act
        using var provider = new ServiceCollection()
            .AddAccountStorage(configuration, contentRoot)
            .BuildServiceProvider();

        // Assert
        Assert.Equal(
            Path.Combine(contentRoot, "data", "accounts.json"),
            Path.GetFullPath(provider.GetRequiredService<AccountStorageOptions>().Path));
        Assert.IsType<JsonAccountStore>(provider.GetRequiredService<IAccountStore>());
        Assert.IsType<AspNetPasswordHasher>(provider.GetRequiredService<IPasswordHasher>());
    }
}

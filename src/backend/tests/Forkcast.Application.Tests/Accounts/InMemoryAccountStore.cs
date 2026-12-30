using Forkcast.Application.Accounts;

namespace Forkcast.Application.Tests.Accounts;

internal sealed class InMemoryAccountStore : IAccountStore
{
    public IReadOnlyList<Account> Accounts { get; private set; } = [];
    public int Loads { get; private set; }
    public Task SaveGate { get; set; } = Task.CompletedTask;

    public Task<IReadOnlyList<Account>> LoadAsync(CancellationToken cancellationToken)
    {
        Loads++;
        return Task.FromResult(Accounts);
    }

    public async Task SaveAsync(IReadOnlyList<Account> accounts, CancellationToken cancellationToken)
    {
        await SaveGate;
        Accounts = accounts;
    }
}

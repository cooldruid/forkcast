namespace Forkcast.Application.Accounts;

public interface IAccountStore
{
    Task<IReadOnlyList<Account>> LoadAsync(CancellationToken cancellationToken);
    Task SaveAsync(IReadOnlyList<Account> accounts, CancellationToken cancellationToken);
}

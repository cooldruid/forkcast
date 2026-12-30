namespace Forkcast.Application.Accounts;

public sealed class AccountService(IAccountStore store, IPasswordHasher hasher)
{
    private readonly SemaphoreSlim _createLock = new(1, 1);
    private readonly string _unknownUserHash = hasher.Hash(Guid.NewGuid().ToString());

    public async Task<bool> HasAccountAsync(CancellationToken cancellationToken) =>
        (await store.LoadAsync(cancellationToken)).Count > 0;

    public async Task<Account> CreateFirstAsync(string userName, string password, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(userName);
        ArgumentNullException.ThrowIfNull(password);

        await _createLock.WaitAsync(cancellationToken);
        try
        {
            if ((await store.LoadAsync(cancellationToken)).Count > 0)
            {
                throw new AccountExistsException();
            }

            var account = new Account(Guid.NewGuid(), userName.Trim(), hasher.Hash(password));
            await store.SaveAsync([account], cancellationToken);
            return account;
        }
        finally
        {
            _createLock.Release();
        }
    }

    public async Task<Account?> AuthenticateAsync(
        string userName, string password, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(userName);
        ArgumentNullException.ThrowIfNull(password);

        var name = userName.Trim();
        var accounts = await store.LoadAsync(cancellationToken);
        var account = accounts.FirstOrDefault(a => string.Equals(a.UserName, name, StringComparison.OrdinalIgnoreCase));
        var verified = hasher.Verify(account?.PasswordHash ?? _unknownUserHash, password);

        return verified ? account : null;
    }

    public async Task<Account?> FindAsync(Guid id, CancellationToken cancellationToken) =>
        (await store.LoadAsync(cancellationToken)).FirstOrDefault(a => a.Id == id);
}

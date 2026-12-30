using Forkcast.Application.Accounts;

namespace Forkcast.Application.Tests.Accounts;

public class AccountServiceTests
{
    private const string Password = "correct horse";

    private readonly InMemoryAccountStore _store = new();
    private readonly FakePasswordHasher _hasher = new();
    private readonly AccountService _service;

    public AccountServiceTests() => _service = new AccountService(_store, _hasher);

    private Task<Account> CreateAsync(string userName = "Vera") =>
        _service.CreateFirstAsync(userName, Password, CancellationToken.None);

    [Fact]
    public async Task HasAccountAsync_NoAccounts_ReturnsFalse()
    {
        // Arrange
        var service = _service;

        // Act
        var exists = await service.HasAccountAsync(CancellationToken.None);

        // Assert
        Assert.False(exists);
    }

    [Fact]
    public async Task HasAccountAsync_AfterCreating_ReturnsTrue()
    {
        // Arrange
        await CreateAsync();

        // Act
        var exists = await _service.HasAccountAsync(CancellationToken.None);

        // Assert
        Assert.True(exists);
    }

    [Fact]
    public async Task CreateFirstAsync_NoAccounts_SavesTrimmedUserName()
    {
        // Arrange
        var userName = "  Vera ";

        // Act
        var account = await CreateAsync(userName);

        // Assert
        Assert.Equal("Vera", account.UserName);
        Assert.NotEqual(Guid.Empty, account.Id);
        Assert.Equal(account, Assert.Single(_store.Accounts));
    }

    [Fact]
    public async Task CreateFirstAsync_NoAccounts_StoresHashInsteadOfPassword()
    {
        // Arrange
        var expectedHash = _hasher.Hash(Password);

        // Act
        await CreateAsync();

        // Assert
        var stored = Assert.Single(_store.Accounts);
        Assert.Equal(expectedHash, stored.PasswordHash);
        Assert.DoesNotContain(Password, stored.PasswordHash);
    }

    [Fact]
    public async Task CreateFirstAsync_AccountExists_ThrowsAndKeepsTheFirst()
    {
        // Arrange
        var first = await CreateAsync();

        // Act
        var exception = await Record.ExceptionAsync(() => CreateAsync("Other"));

        // Assert
        Assert.IsType<AccountExistsException>(exception);
        Assert.Equal(first, Assert.Single(_store.Accounts));
    }

    [Fact]
    public async Task CreateFirstAsync_WhileAnotherIsSaving_WaitsAndIsRefused()
    {
        // Arrange
        var gate = new TaskCompletionSource();
        _store.SaveGate = gate.Task;
        var first = CreateAsync();

        // Act
        var second = CreateAsync("Other");
        var loadsWhileSaving = _store.Loads;
        gate.SetResult();
        var account = await first;
        var exception = await Record.ExceptionAsync(() => second);

        // Assert
        Assert.Equal(1, loadsWhileSaving);
        Assert.IsType<AccountExistsException>(exception);
        Assert.Equal(account, Assert.Single(_store.Accounts));
    }

    [Theory]
    [InlineData("Vera")]
    [InlineData("vERA")]
    [InlineData("  vera ")]
    public async Task AuthenticateAsync_RightPassword_ReturnsAccount(string userName)
    {
        // Arrange
        var created = await CreateAsync();

        // Act
        var account = await _service.AuthenticateAsync(userName, Password, CancellationToken.None);

        // Assert
        Assert.Equal(created, account);
    }

    [Fact]
    public async Task AuthenticateAsync_WrongPassword_ReturnsNull()
    {
        // Arrange
        await CreateAsync();

        // Act
        var account = await _service.AuthenticateAsync("Vera", "wrong password", CancellationToken.None);

        // Assert
        Assert.Null(account);
    }

    [Fact]
    public async Task AuthenticateAsync_UnknownUserName_ReturnsNullAfterVerifyingAPassword()
    {
        // Arrange
        await CreateAsync();

        // Act
        var account = await _service.AuthenticateAsync("Other", Password, CancellationToken.None);

        // Assert
        Assert.Null(account);
        Assert.Equal(1, _hasher.Verifications);
    }

    [Fact]
    public async Task FindAsync_KnownId_ReturnsAccount()
    {
        // Arrange
        var created = await CreateAsync();

        // Act
        var account = await _service.FindAsync(created.Id, CancellationToken.None);

        // Assert
        Assert.Equal(created, account);
    }

    [Fact]
    public async Task FindAsync_UnknownId_ReturnsNull()
    {
        // Arrange
        await CreateAsync();

        // Act
        var account = await _service.FindAsync(Guid.NewGuid(), CancellationToken.None);

        // Assert
        Assert.Null(account);
    }
}

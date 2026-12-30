using Forkcast.Application.Accounts;

namespace Forkcast.Infrastructure.Accounts.Tests;

public sealed class JsonAccountStoreTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("forkcast-accounts-").FullName;
    private readonly string _path;
    private readonly JsonAccountStore _store;

    public JsonAccountStoreTests()
    {
        _path = Path.Combine(_root, "data", "accounts.json");
        _store = new JsonAccountStore(new AccountStorageOptions { Path = _path });
    }

    public void Dispose() => Directory.Delete(_root, recursive: true);

    private static Account CreateAccount(string userName = "vasil") => new(Guid.NewGuid(), userName, "secret-hash");

    private void WriteFile(string content)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        File.WriteAllText(_path, content);
    }

    [Fact]
    public async Task LoadAsync_MissingFile_ReturnsNoAccounts()
    {
        // Arrange
        var store = _store;

        // Act
        var accounts = await store.LoadAsync(CancellationToken.None);

        // Assert
        Assert.Empty(accounts);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("null")]
    [InlineData("[]")]
    [InlineData("{}")]
    [InlineData("""{ "accounts": null }""")]
    [InlineData("""{ "accounts": [] }""")]
    [InlineData("""{ "accounts": [null] }""")]
    [InlineData("""{ "acounts": [] }""")]
    [InlineData("""{ "accounts": [{ "userName": "a", "passwordHash": "h" }] }""")]
    [InlineData("""{ "accounts": [{ "id": "not-a-guid", "userName": "a", "passwordHash": "h" }] }""")]
    [InlineData("""{ "accounts": [{ "id": "00000000-0000-0000-0000-000000000000", "userName": "a", "passwordHash": "h" }] }""")]
    [InlineData("""{ "accounts": [{ "id": "6f9619ff-8b86-d011-b42d-00c04fc964ff", "userName": "", "passwordHash": "h" }] }""")]
    [InlineData("""{ "accounts": [{ "id": "6f9619ff-8b86-d011-b42d-00c04fc964ff", "userName": "a" }] }""")]
    [InlineData("""{ "accounts": [{ "id": "6f9619ff-8b86-d011-b42d-00c04fc964ff", "userName": "a", "passwordHash": null }] }""")]
    public async Task LoadAsync_DamagedFile_ThrowsAccountStorageException(string content)
    {
        // Arrange
        WriteFile(content);

        // Act
        var exception = await Record.ExceptionAsync(() => _store.LoadAsync(CancellationToken.None));

        // Assert
        Assert.IsType<AccountStorageException>(exception);
    }

    [Fact]
    public async Task LoadAsync_InvalidJsonNextToPasswordHash_KeepsHashOutOfTheException()
    {
        // Arrange
        WriteFile("""{ "accounts": [{ "passwordHash": nsecret-hash }] }""");

        // Act
        var exception = await Record.ExceptionAsync(() => _store.LoadAsync(CancellationToken.None));

        // Assert
        Assert.DoesNotContain("secret", Assert.IsType<AccountStorageException>(exception).ToString());
    }

    [Fact]
    public async Task LoadAsync_PathIsADirectory_ThrowsAccountStorageException()
    {
        // Arrange
        Directory.CreateDirectory(_path);

        // Act
        var exception = await Record.ExceptionAsync(() => _store.LoadAsync(CancellationToken.None));

        // Assert
        Assert.IsType<AccountStorageException>(exception);
    }

    [Fact]
    public async Task SaveAsync_ThenLoad_ReturnsSameAccounts()
    {
        // Arrange
        Account[] accounts = [CreateAccount(), CreateAccount("maria")];

        // Act
        await _store.SaveAsync(accounts, CancellationToken.None);
        var loaded = await _store.LoadAsync(CancellationToken.None);

        // Assert
        Assert.Equal(accounts, loaded);
    }

    [Fact]
    public async Task SaveAsync_NewFile_IsReadableByOwnerOnly()
    {
        // Arrange
        var account = CreateAccount();

        // Act
        await _store.SaveAsync([account], CancellationToken.None);

        // Assert
        if (!OperatingSystem.IsWindows())
        {
            Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite, File.GetUnixFileMode(_path));
        }
    }

    [Fact]
    public async Task SaveAsync_TargetCannotBeReplaced_ThrowsWithoutHashAndRemovesTemporaryFile()
    {
        // Arrange
        Directory.CreateDirectory(_path);

        // Act
        var exception = await Record.ExceptionAsync(
            () => _store.SaveAsync([CreateAccount()], CancellationToken.None));

        // Assert
        Assert.DoesNotContain("secret", Assert.IsType<AccountStorageException>(exception).ToString());
        Assert.Empty(Directory.GetFiles(Path.GetDirectoryName(_path)!));
    }
}

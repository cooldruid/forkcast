using Forkcast.Application.Settings;

namespace Forkcast.Infrastructure.Settings.Tests;

public sealed class JsonSettingsStoreTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("forkcast-settings-").FullName;
    private readonly string _path;
    private readonly JsonSettingsStore _store;

    public JsonSettingsStoreTests()
    {
        _path = Path.Combine(_root, "data", "settings.json");
        _store = new JsonSettingsStore(new SettingsStorageOptions { Path = _path });
    }

    public void Dispose() => Directory.Delete(_root, recursive: true);

    private static AppSettings CreateSettings(string term = "vegan") => new()
    {
        BaseTerms = [term],
        Diet = "vegetarian",
        Mealie = new MealieConnection
        {
            Url = new Uri("http://mealie.lan:9000/sub/"),
            Token = "secret-token",
            AllowUntrustedCertificates = true,
        },
    };

    private void WriteFile(string content)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        File.WriteAllText(_path, content);
    }

    [Fact]
    public async Task LoadAsync_MissingFile_ReturnsDefaults()
    {
        // Arrange
        var store = _store;

        // Act
        var settings = await store.LoadAsync(CancellationToken.None);

        // Assert
        Assert.Empty(settings.BaseTerms);
        Assert.Null(settings.Mealie);
    }

    [Fact]
    public async Task LoadAsync_FileWithoutDiet_LoadsNoDiet()
    {
        // Arrange
        WriteFile("""{ "baseTerms": ["vegan"], "mealie": null }""");

        // Act
        var settings = await _store.LoadAsync(CancellationToken.None);

        // Assert
        Assert.Null(settings.Diet);
        Assert.Equal(["vegan"], settings.BaseTerms);
    }

    [Fact]
    public async Task LoadAsync_FileWithoutUntrustedCertificatesField_LoadsItAsFalse()
    {
        // Arrange
        WriteFile("""{ "baseTerms": [], "mealie": { "url": "https://mealie.lan/", "token": "t" } }""");

        // Act
        var settings = await _store.LoadAsync(CancellationToken.None);

        // Assert
        Assert.False(settings.Mealie!.AllowUntrustedCertificates);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("null")]
    [InlineData("""{ "baseTerms": null }""")]
    [InlineData("""{ "baseTerms": [null] }""")]
    [InlineData("""{ "baseTrems": ["vegan"] }""")]
    [InlineData("""{ "mealie": { "url": "http://mealie.lan/" } }""")]
    [InlineData("""{ "mealie": { "url": "http://mealie.lan/", "token": null } }""")]
    [InlineData("""{ "mealie": { "url": "/relative", "token": "t" } }""")]
    [InlineData("""{ "mealie": { "url": "http://mealie.lan/", "token": "t", "allowUntrustedCertificates": null } }""")]
    public async Task LoadAsync_InvalidJson_ThrowsSettingsStorageException(string content)
    {
        // Arrange
        WriteFile(content);

        // Act
        var exception = await Record.ExceptionAsync(() => _store.LoadAsync(CancellationToken.None));

        // Assert
        Assert.IsType<SettingsStorageException>(exception);
    }

    [Fact]
    public async Task LoadAsync_InvalidJsonNextToToken_KeepsTokenOutOfTheException()
    {
        // Arrange
        WriteFile("""{ "mealie": { "url": "http://mealie.lan/", "token": nsecret-token } }""");

        // Act
        var exception = await Record.ExceptionAsync(() => _store.LoadAsync(CancellationToken.None));

        // Assert
        Assert.DoesNotContain("secret", Assert.IsType<SettingsStorageException>(exception).ToString());
    }

    [Fact]
    public async Task LoadAsync_PathIsADirectory_ThrowsSettingsStorageException()
    {
        // Arrange
        Directory.CreateDirectory(_path);

        // Act
        var exception = await Record.ExceptionAsync(() => _store.LoadAsync(CancellationToken.None));

        // Assert
        Assert.IsType<SettingsStorageException>(exception);
    }

    [Fact]
    public async Task SaveAsync_ThenLoad_ReturnsSameSettings()
    {
        // Arrange
        var settings = CreateSettings();

        // Act
        await _store.SaveAsync(settings, CancellationToken.None);
        var loaded = await _store.LoadAsync(CancellationToken.None);

        // Assert
        Assert.Equal(settings.BaseTerms, loaded.BaseTerms);
        Assert.Equal(settings.Diet, loaded.Diet);
        Assert.Equal(settings.Mealie, loaded.Mealie);
    }

    [Fact]
    public async Task SaveAsync_ExistingFile_ReplacesIt()
    {
        // Arrange
        await _store.SaveAsync(CreateSettings(), CancellationToken.None);

        // Act
        await _store.SaveAsync(new AppSettings { BaseTerms = ["vegetarian"] }, CancellationToken.None);

        // Assert
        var loaded = await _store.LoadAsync(CancellationToken.None);
        Assert.Equal(["vegetarian"], loaded.BaseTerms);
        Assert.Null(loaded.Mealie);
        Assert.Equal([_path], Directory.GetFiles(Path.GetDirectoryName(_path)!));
    }

    [Fact]
    public async Task SaveAsync_NewFile_IsReadableByOwnerOnly()
    {
        // Arrange
        var settings = CreateSettings();

        // Act
        await _store.SaveAsync(settings, CancellationToken.None);

        // Assert
        if (!OperatingSystem.IsWindows())
        {
            Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite, File.GetUnixFileMode(_path));
        }
    }

    [Fact]
    public async Task SaveAsync_Cancelled_KeepsExistingFileAndLeavesNoTemporaryFile()
    {
        // Arrange
        await _store.SaveAsync(CreateSettings(), CancellationToken.None);
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        // Act
        var exception = await Record.ExceptionAsync(
            () => _store.SaveAsync(new AppSettings { BaseTerms = ["vegetarian"] }, cancellation.Token));

        // Assert
        Assert.IsAssignableFrom<OperationCanceledException>(exception);
        Assert.Equal(["vegan"], (await _store.LoadAsync(CancellationToken.None)).BaseTerms);
        Assert.Equal([_path], Directory.GetFiles(Path.GetDirectoryName(_path)!));
    }

    [Fact]
    public async Task SaveAsync_TargetCannotBeReplaced_ThrowsAndRemovesTemporaryFile()
    {
        // Arrange
        Directory.CreateDirectory(_path);

        // Act
        var exception = await Record.ExceptionAsync(
            () => _store.SaveAsync(CreateSettings(), CancellationToken.None));

        // Assert
        Assert.IsType<SettingsStorageException>(exception);
        Assert.Empty(Directory.GetFiles(Path.GetDirectoryName(_path)!));
    }
}

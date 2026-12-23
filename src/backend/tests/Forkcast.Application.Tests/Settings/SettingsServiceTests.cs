using Forkcast.Application.Settings;

namespace Forkcast.Application.Tests.Settings;

public class SettingsServiceTests
{
    private static readonly MealieConnection Saved =
        new() { Url = new Uri("http://mealie.lan:9000/"), Token = "saved-token" };

    private readonly InMemorySettingsStore _store = new() { Settings = new AppSettings { Mealie = Saved } };
    private readonly SettingsService _service;

    public SettingsServiceTests() => _service = new SettingsService(_store);

    private static MealieUpdate Mealie(string url, string? token = null) => new() { Url = new Uri(url), Token = token };

    private static SettingsUpdate Update(MealieUpdate? mealie, params string[] baseTerms) =>
        new() { BaseTerms = baseTerms, Mealie = mealie };

    [Theory]
    [InlineData("http://mealie.lan:9000/", null)]
    [InlineData("http://mealie.lan:9000", null)]
    [InlineData("HTTP://MEALIE.LAN:9000", "  ")]
    public async Task UpdateAsync_SameUrlWithoutToken_KeepsSavedToken(string url, string? token)
    {
        // Arrange
        var update = Update(Mealie(url, token));

        // Act
        var settings = await _service.UpdateAsync(update, CancellationToken.None);

        // Assert
        Assert.Equal(Saved, settings.Mealie);
        Assert.Equal(Saved, _store.Settings.Mealie);
    }

    [Theory]
    [InlineData("http://other.lan:9000/")]
    [InlineData("https://mealie.lan:9000/")]
    [InlineData("http://mealie.lan/")]
    [InlineData("http://mealie.lan:9000/sub/")]
    public async Task UpdateAsync_NewUrlWithoutToken_ThrowsAndSavesNothing(string url)
    {
        // Arrange
        var update = Update(Mealie(url));

        // Act
        var exception = await Record.ExceptionAsync(() => _service.UpdateAsync(update, CancellationToken.None));

        // Assert
        Assert.IsType<MealieTokenRequiredException>(exception);
        Assert.Equal(0, _store.Saves);
    }

    [Fact]
    public async Task UpdateAsync_NewUrlWithToken_SavesBothWithTrailingSlash()
    {
        // Arrange
        var update = Update(Mealie("http://other.lan/mealie", " new-token "));

        // Act
        await _service.UpdateAsync(update, CancellationToken.None);

        // Assert
        Assert.Equal("http://other.lan/mealie/", _store.Settings.Mealie!.Url.OriginalString);
        Assert.Equal("new-token", _store.Settings.Mealie.Token);
    }

    [Fact]
    public async Task UpdateAsync_NoSavedTokenAndNoneGiven_Throws()
    {
        // Arrange
        _store.Settings = new AppSettings();
        var update = Update(Mealie("http://mealie.lan:9000/"));

        // Act
        var exception = await Record.ExceptionAsync(() => _service.UpdateAsync(update, CancellationToken.None));

        // Assert
        Assert.IsType<MealieTokenRequiredException>(exception);
    }

    [Fact]
    public async Task UpdateAsync_ClearedConnection_ForgetsTheToken()
    {
        // Arrange
        await _service.UpdateAsync(Update(null), CancellationToken.None);
        var update = Update(Mealie("http://mealie.lan:9000/"));

        // Act
        var exception = await Record.ExceptionAsync(() => _service.UpdateAsync(update, CancellationToken.None));

        // Assert
        Assert.IsType<MealieTokenRequiredException>(exception);
        Assert.Null(_store.Settings.Mealie);
    }

    [Fact]
    public async Task UpdateAsync_UntidyBaseTerms_TrimsAndDropsDuplicates()
    {
        // Arrange
        var update = Update(null, " vegan ", "VEGAN", "gluten free");

        // Act
        var settings = await _service.UpdateAsync(update, CancellationToken.None);

        // Assert
        Assert.Equal(["vegan", "gluten free"], settings.BaseTerms);
    }

    [Fact]
    public async Task UpdateAsync_WhileAnotherUpdateIsSaving_WaitsBeforeLoading()
    {
        // Arrange
        var gate = new TaskCompletionSource();
        _store.SaveGate = gate.Task;
        var first = _service.UpdateAsync(Update(null), CancellationToken.None);

        // Act
        var second = _service.UpdateAsync(Update(Mealie("http://mealie.lan:9000/")), CancellationToken.None);
        var loadsWhileSaving = _store.Loads;
        gate.SetResult();
        await first;
        var exception = await Record.ExceptionAsync(() => second);

        // Assert
        Assert.Equal(1, loadsWhileSaving);
        Assert.IsType<MealieTokenRequiredException>(exception);
        Assert.Null(_store.Settings.Mealie);
    }

    [Fact]
    public async Task ResolveMealieAsync_SameUrlWithoutToken_UsesSavedTokenWithoutSaving()
    {
        // Arrange
        var update = Mealie("http://mealie.lan:9000");

        // Act
        var connection = await _service.ResolveMealieAsync(update, CancellationToken.None);

        // Assert
        Assert.Equal(Saved, connection);
        Assert.Equal(0, _store.Saves);
    }

    [Fact]
    public async Task ResolveMealieAsync_NewUrlWithoutToken_Throws()
    {
        // Arrange
        var update = Mealie("http://other.lan:9000/");

        // Act
        var exception = await Record.ExceptionAsync(() => _service.ResolveMealieAsync(update, CancellationToken.None));

        // Assert
        Assert.IsType<MealieTokenRequiredException>(exception);
    }
}

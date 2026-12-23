using Forkcast.Application.Mealie;
using Forkcast.Application.Settings;
using Forkcast.Application.Tests.Settings;

namespace Forkcast.Application.Tests.Mealie;

public class MealieRecipeServiceTests
{
    private const string Url = "https://example.com/lentil-stew";

    private static readonly Uri RecipeUrl = new(Url);

    private readonly InMemorySettingsStore _store = new()
    {
        Settings = new AppSettings
        {
            Mealie = new MealieConnection { Url = new Uri("http://mealie.lan:9000/"), Token = "saved-token" },
        },
    };

    [Fact]
    public async Task AddAsync_NewRecipe_ImportsAndTagsItAndReturnsTrue()
    {
        // Arrange
        var client = new RecordingMealieClient();
        var service = new MealieRecipeService(_store, client);

        // Act
        var added = await service.AddAsync(RecipeUrl, CancellationToken.None);

        // Assert
        Assert.True(added);
        Assert.Equal([$"has {Url}", $"import {Url}", "tag lentil-stew forkcast"], client.Calls);
    }

    [Fact]
    public async Task AddAsync_RecipeAlreadyInMealie_ChangesNothingAndReturnsFalse()
    {
        // Arrange
        var client = new RecordingMealieClient { HasRecipe = true };
        var service = new MealieRecipeService(_store, client);

        // Act
        var added = await service.AddAsync(RecipeUrl, CancellationToken.None);

        // Assert
        Assert.False(added);
        Assert.Equal([$"has {Url}"], client.Calls);
    }

    [Fact]
    public async Task AddAsync_NoConnection_ThrowsMealieNotConfigured()
    {
        // Arrange
        _store.Settings = new AppSettings();
        var client = new RecordingMealieClient();
        var service = new MealieRecipeService(_store, client);

        // Act
        var exception = await Record.ExceptionAsync(() => service.AddAsync(RecipeUrl, CancellationToken.None));

        // Assert
        Assert.IsType<MealieNotConfiguredException>(exception);
        Assert.Empty(client.Calls);
    }

    [Fact]
    public async Task AddAsync_LookupFails_ImportsNothing()
    {
        // Arrange
        var error = new MealieConnectionException(MealieFailure.Unreachable, "failed");
        var client = new RecordingMealieClient { LookupError = error };
        var service = new MealieRecipeService(_store, client);

        // Act
        var exception = await Record.ExceptionAsync(() => service.AddAsync(RecipeUrl, CancellationToken.None));

        // Assert
        Assert.Same(error, exception);
        Assert.Equal([$"has {Url}"], client.Calls);
    }

    [Fact]
    public async Task AddAsync_ImportFails_TagsNothing()
    {
        // Arrange
        var error = new MealieConnectionException(MealieFailure.ImportFailed, "failed");
        var client = new RecordingMealieClient { ImportError = error };
        var service = new MealieRecipeService(_store, client);

        // Act
        var exception = await Record.ExceptionAsync(() => service.AddAsync(RecipeUrl, CancellationToken.None));

        // Assert
        Assert.Same(error, exception);
        Assert.Equal([$"has {Url}", $"import {Url}"], client.Calls);
    }
}

using Forkcast.Application.Mealie;
using Forkcast.Application.Settings;

namespace Forkcast.Api.Tests.Settings;

internal sealed class StubMealieClient(MealieFailure? failure = null, bool knownRecipe = false) : IMealieClient
{
    public List<MealieConnection> Connections { get; } = [];
    public List<Uri> ImportedUrls { get; } = [];
    public List<(string Slug, string Tag)> Tags { get; } = [];

    public Task<string> TestAsync(MealieConnection connection, CancellationToken cancellationToken)
    {
        Connections.Add(connection);
        return failure is { } value
            ? throw Failure(value)
            : Task.FromResult("anna");
    }

    public Task<bool> HasRecipeAsync(MealieConnection connection, Uri recipeUrl, CancellationToken cancellationToken)
    {
        Connections.Add(connection);
        return failure is { } value
            and not (MealieFailure.ImportFailed or MealieFailure.ImportTimedOut or MealieFailure.TaggingFailed)
            ? throw Failure(value)
            : Task.FromResult(knownRecipe);
    }

    public Task<string> ImportRecipeAsync(
        MealieConnection connection, Uri recipeUrl, CancellationToken cancellationToken)
    {
        if (failure is { } value and (MealieFailure.ImportFailed or MealieFailure.ImportTimedOut))
        {
            throw Failure(value);
        }

        ImportedUrls.Add(recipeUrl);
        return Task.FromResult("lentil-stew");
    }

    public Task TagRecipeAsync(
        MealieConnection connection, string slug, string tag, CancellationToken cancellationToken)
    {
        if (failure is MealieFailure.TaggingFailed)
        {
            throw Failure(MealieFailure.TaggingFailed);
        }

        Tags.Add((slug, tag));
        return Task.CompletedTask;
    }

    private static MealieConnectionException Failure(MealieFailure value) => new(value, "The stub failed.");
}

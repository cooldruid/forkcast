using Forkcast.Application.Mealie;
using Forkcast.Application.Settings;

namespace Forkcast.Application.Tests.Mealie;

internal sealed class RecordingMealieClient : IMealieClient
{
    public List<string> Calls { get; } = [];
    public bool HasRecipe { get; init; }
    public Exception? LookupError { get; init; }
    public Exception? ImportError { get; init; }

    public Task<string> TestAsync(MealieConnection connection, CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    public Task<bool> HasRecipeAsync(MealieConnection connection, Uri recipeUrl, CancellationToken cancellationToken)
    {
        Calls.Add($"has {recipeUrl}");
        return LookupError is null ? Task.FromResult(HasRecipe) : Task.FromException<bool>(LookupError);
    }

    public Task<string> ImportRecipeAsync(
        MealieConnection connection, Uri recipeUrl, CancellationToken cancellationToken)
    {
        Calls.Add($"import {recipeUrl}");
        return ImportError is null ? Task.FromResult("lentil-stew") : Task.FromException<string>(ImportError);
    }

    public Task TagRecipeAsync(
        MealieConnection connection, string slug, string tag, CancellationToken cancellationToken)
    {
        Calls.Add($"tag {slug} {tag}");
        return Task.CompletedTask;
    }
}

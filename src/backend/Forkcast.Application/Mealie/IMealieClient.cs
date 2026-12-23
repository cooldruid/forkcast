using Forkcast.Application.Settings;

namespace Forkcast.Application.Mealie;

public interface IMealieClient
{
    Task<string> TestAsync(MealieConnection connection, CancellationToken cancellationToken);
    Task<bool> HasRecipeAsync(MealieConnection connection, Uri recipeUrl, CancellationToken cancellationToken);
    Task<string> ImportRecipeAsync(MealieConnection connection, Uri recipeUrl, CancellationToken cancellationToken);
    Task TagRecipeAsync(MealieConnection connection, string slug, string tag, CancellationToken cancellationToken);
}

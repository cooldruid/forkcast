using Forkcast.Application.Settings;

namespace Forkcast.Application.Mealie;

public sealed class MealieRecipeService(ISettingsStore store, IMealieClient client)
{
    private const string Tag = "forkcast";

    public async Task<bool> AddAsync(Uri recipeUrl, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(recipeUrl);

        var settings = await store.LoadAsync(cancellationToken);
        var connection = settings.Mealie ?? throw new MealieNotConfiguredException();

        if (await client.HasRecipeAsync(connection, recipeUrl, cancellationToken))
        {
            return false;
        }

        var slug = await client.ImportRecipeAsync(connection, recipeUrl, cancellationToken);
        await client.TagRecipeAsync(connection, slug, Tag, cancellationToken);
        return true;
    }
}

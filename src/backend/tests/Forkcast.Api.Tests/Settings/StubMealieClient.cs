using Forkcast.Application.Mealie;
using Forkcast.Application.Settings;

namespace Forkcast.Api.Tests.Settings;

internal sealed class StubMealieClient(MealieFailure? failure = null) : IMealieClient
{
    public List<MealieConnection> Connections { get; } = [];

    public Task<string> TestAsync(MealieConnection connection, CancellationToken cancellationToken)
    {
        Connections.Add(connection);
        return failure is { } value
            ? throw new MealieConnectionException(value, "The stub failed.")
            : Task.FromResult("anna");
    }

    public Task<bool> HasRecipeAsync(MealieConnection connection, Uri recipeUrl, CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    public Task<string> ImportRecipeAsync(
        MealieConnection connection, Uri recipeUrl, CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    public Task TagRecipeAsync(
        MealieConnection connection, string slug, string tag, CancellationToken cancellationToken) =>
        throw new NotSupportedException();
}

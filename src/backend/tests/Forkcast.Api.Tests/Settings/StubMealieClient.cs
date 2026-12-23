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
}

using Forkcast.Application.Settings;

namespace Forkcast.Application.Mealie;

public interface IMealieClient
{
    Task<string> TestAsync(MealieConnection connection, CancellationToken cancellationToken);
}

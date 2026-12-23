using Forkcast.Application.Settings;

namespace Forkcast.Application.Tests.Settings;

internal sealed class InMemorySettingsStore : ISettingsStore
{
    public AppSettings Settings { get; set; } = new();
    public int Loads { get; private set; }
    public int Saves { get; private set; }
    public Task SaveGate { get; set; } = Task.CompletedTask;

    public Task<AppSettings> LoadAsync(CancellationToken cancellationToken)
    {
        Loads++;
        return Task.FromResult(Settings);
    }

    public async Task SaveAsync(AppSettings settings, CancellationToken cancellationToken)
    {
        await SaveGate;
        Settings = settings;
        Saves++;
    }
}

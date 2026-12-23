namespace Forkcast.Infrastructure.Settings;

public sealed record SettingsStorageOptions
{
    public string Path { get; init; } = "data/settings.json";
}

namespace Forkcast.Application.Settings;

public sealed record SettingsUpdate
{
    public required IReadOnlyList<string> BaseTerms { get; init; }
    public MealieUpdate? Mealie { get; init; }
}

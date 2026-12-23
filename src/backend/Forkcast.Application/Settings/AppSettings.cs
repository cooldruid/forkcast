namespace Forkcast.Application.Settings;

public sealed record AppSettings
{
    public IReadOnlyList<string> BaseTerms { get; init; } = [];
    public MealieConnection? Mealie { get; init; }
}

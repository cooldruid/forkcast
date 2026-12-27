using Forkcast.Application.Settings;

namespace Forkcast.Api.Settings;

public sealed record SettingsResponse(IReadOnlyList<string> BaseTerms, string? Diet, MealieResponse? Mealie)
{
    public static SettingsResponse From(AppSettings settings) =>
        new(settings.BaseTerms, settings.Diet, settings.Mealie is { } mealie ? MealieResponse.From(mealie) : null);
}

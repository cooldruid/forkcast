using Forkcast.Application.Settings;

namespace Forkcast.Api.Settings;

public sealed record SettingsResponse(IReadOnlyList<string> BaseTerms, MealieResponse? Mealie)
{
    public static SettingsResponse From(AppSettings settings) =>
        new(settings.BaseTerms, settings.Mealie is { } mealie ? MealieResponse.From(mealie) : null);
}

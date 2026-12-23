using Forkcast.Application.Mealie;
using Forkcast.Application.Settings;

namespace Forkcast.Api.Settings;

public static class SettingsEndpoints
{
    public static void MapSettingsEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/settings", GetAsync);
        endpoints.MapPut("/api/settings", UpdateAsync);
        endpoints.MapPost("/api/settings/mealie/test", TestMealieAsync);
    }

    private static async Task<IResult> GetAsync(SettingsService service, CancellationToken cancellationToken) =>
        Results.Ok(SettingsResponse.From(await service.GetAsync(cancellationToken)));

    private static async Task<IResult> UpdateAsync(
        SettingsRequest request, SettingsService service, CancellationToken cancellationToken)
    {
        var errors = request.GetErrors();
        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors, detail: string.Join(' ', errors.Values.SelectMany(e => e)));
        }

        var settings = await service.UpdateAsync(request.ToUpdate(), cancellationToken);
        return Results.Ok(SettingsResponse.From(settings));
    }

    private static async Task<IResult> TestMealieAsync(
        MealieRequest request, SettingsService service, IMealieClient client, CancellationToken cancellationToken)
    {
        var errors = new Dictionary<string, string[]>();
        request.AddErrors(errors);
        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors, detail: string.Join(' ', errors.Values.SelectMany(e => e)));
        }

        var connection = await service.ResolveMealieAsync(request.ToUpdate(), cancellationToken);
        return Results.Ok(new MealieTestResponse(await client.TestAsync(connection, cancellationToken)));
    }
}

using Forkcast.Application.Settings;

namespace Forkcast.Api.Settings;

public static class SettingsEndpoints
{
    public static void MapSettingsEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/settings", GetAsync);
        endpoints.MapPut("/api/settings", UpdateAsync);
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
}

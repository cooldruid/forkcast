using Forkcast.Api.Debugging;
using Forkcast.Application.Settings;
using Forkcast.Domain.Batches;

namespace Forkcast.Api.Batches;

public static class BatchEndpoints
{
    public static void MapBatchEndpoints(this IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost("/api/batch", FindBatchAsync);

    private static async Task<IResult> FindBatchAsync(
        BatchRequest request,
        BatchService service,
        ISettingsStore settingsStore,
        DebugMode debugMode,
        CancellationToken cancellationToken)
    {
        var errors = request.GetErrors();
        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        var settings = await settingsStore.LoadAsync(cancellationToken);
        var evidence = request.ToEvidence() with { Diet = settings.Diet };
        var batch = await service.FindAsync(
            evidence, settings.BaseTerms, request.ToSeenUrls(), request.Seed ?? 0, request.Round, cancellationToken);
        return Results.Ok(BatchResponse.From(batch, debugMode.IsEnabled));
    }
}

using Forkcast.Domain.Batches;

namespace Forkcast.Api.Batches;

public static class BatchEndpoints
{
    public static void MapBatchEndpoints(this IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost("/api/batch", FindBatchAsync);

    private static async Task<IResult> FindBatchAsync(
        BatchRequest request, BatchService service, CancellationToken cancellationToken)
    {
        var errors = request.GetErrors();
        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        var batch = await service.FindAsync(
            request.ToEvidence(), request.ToSeenUrls(), request.Seed, request.Round, cancellationToken);
        return Results.Ok(BatchResponse.From(batch));
    }
}

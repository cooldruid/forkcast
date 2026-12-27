using Forkcast.Api.Debugging;
using Forkcast.Application.Settings;
using Forkcast.Domain.Quiz;

namespace Forkcast.Api.Quiz;

public static class QuizEndpoints
{
    public static void MapQuizEndpoints(this IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost("/api/quiz/next", NextAsync);

    private static async Task<IResult> NextAsync(
        QuizRequest request,
        QuestionPicker picker,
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
        return Results.Ok(QuizStepResponse.From(picker.Next(evidence, request.Seed), debugMode.IsEnabled));
    }
}

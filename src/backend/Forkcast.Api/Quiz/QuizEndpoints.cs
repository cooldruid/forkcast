using Forkcast.Api.Debugging;
using Forkcast.Domain.Quiz;

namespace Forkcast.Api.Quiz;

public static class QuizEndpoints
{
    public static void MapQuizEndpoints(this IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost("/api/quiz/next", Next);

    private static IResult Next(QuizRequest request, QuestionPicker picker, DebugMode debugMode)
    {
        var errors = request.GetErrors();
        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        return Results.Ok(QuizStepResponse.From(picker.Next(request.ToEvidence(), request.Seed), debugMode.IsEnabled));
    }
}

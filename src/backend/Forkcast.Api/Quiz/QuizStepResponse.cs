using Forkcast.Domain.Quiz;

namespace Forkcast.Api.Quiz;

public sealed record QuizStepResponse(AskedQuestionResponse? Question, double Progress)
{
    public static QuizStepResponse From(QuizStep step) => new(
        step.Question is { } question ? AskedQuestionResponse.From(question) : null,
        step.Progress);
}

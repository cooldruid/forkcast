using System.Text.Json.Serialization;
using Forkcast.Domain.Diagnostics;
using Forkcast.Domain.Quiz;

namespace Forkcast.Api.Quiz;

public sealed record QuizStepResponse(
    AskedQuestionResponse? Question,
    double Progress,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] QuizTrace? Debug = null)
{
    public static QuizStepResponse From(QuizStep step, bool includeDebug) => new(
        step.Question is { } question ? AskedQuestionResponse.From(question) : null,
        step.Progress,
        includeDebug ? step.Trace : null);
}

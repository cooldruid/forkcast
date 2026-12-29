using System.Text.Json.Serialization;
using Forkcast.Domain.Quiz;

namespace Forkcast.Api.Quiz;

public sealed record AskedQuestionResponse(
    string Id,
    string Text,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    IReadOnlyList<AnswerOptionResponse>? Options = null)
{
    public static AskedQuestionResponse From(AskedQuestion question) => new(
        question.Id,
        question.Text,
        question.Options is { } options ? [.. options.Select(AnswerOptionResponse.From)] : null);
}

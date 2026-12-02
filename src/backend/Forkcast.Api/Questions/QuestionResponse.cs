using Forkcast.Domain.Questions;

namespace Forkcast.Api.Questions;

public sealed record QuestionResponse(string Id, string Text, IReadOnlyList<OptionResponse> Options)
{
    public static QuestionResponse From(Question question) => new(
        question.Id,
        question.Text,
        [.. question.Options.Select(o => new OptionResponse(o.Id, o.Label))]);
}

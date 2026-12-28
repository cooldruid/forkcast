using Forkcast.Domain.Questions;

namespace Forkcast.Api.Quiz;

public sealed record AnswerOptionResponse(string Id, string Label)
{
    public static AnswerOptionResponse From(AnswerOption option) => new(option.Id, option.Label);
}

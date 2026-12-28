using Forkcast.Domain.Questions;

namespace Forkcast.Domain.Quiz;

public sealed record AskedQuestion(string Id, string Text)
{
    public IReadOnlyList<AnswerOption>? Options { get; init; }
}

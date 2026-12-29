namespace Forkcast.Domain.Quiz;

public sealed record QuizAnswer(string QuestionId, string Value)
{
    public IReadOnlyList<string> Picks { get; init; } = [];
}

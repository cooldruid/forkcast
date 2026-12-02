namespace Forkcast.Domain.Questions;

public sealed record ResolvedAnswers
{
    public required Answers Answers { get; init; }
    public required IReadOnlyList<RandomPick> RandomPicks { get; init; }
}

namespace Forkcast.Domain.Quiz;

public sealed record QuizStatus(
    int AnswerCount,
    int TraitCount,
    IReadOnlySet<string> AnsweredIds,
    IReadOnlyList<DimensionStatus> Dimensions);

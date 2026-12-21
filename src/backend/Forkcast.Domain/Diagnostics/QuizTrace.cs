namespace Forkcast.Domain.Diagnostics;

public sealed record QuizTrace(
    int AnswerCount,
    int MaxQuestions,
    double StopMass,
    double MinGain,
    string? StopReason,
    BeliefTrace Belief,
    IReadOnlyList<QuestionTrace> Questions);

namespace Forkcast.Domain.Diagnostics;

public sealed record QuizTrace(
    int AnswerCount,
    int MaxQuestions,
    int TraitCount,
    int MaxTraitQuestions,
    int QuestionsAfterYes,
    double MinGain,
    string? StopReason,
    string? QuestionKind,
    string? Dimension,
    BeliefTrace Belief,
    IReadOnlyList<QuestionTrace> Questions);

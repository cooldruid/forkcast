namespace Forkcast.Domain.Quiz;

internal sealed record QuestionDecision(
    string? Kind,
    string? Dimension,
    IReadOnlyList<QuestionCandidate> Candidates,
    QuestionCandidate? Chosen,
    IReadOnlyList<QuestionCandidate> Pool,
    string? StopReason);

namespace Forkcast.Domain.Quiz;

internal sealed record QuestionCandidate(AskedQuestion Question, double Score, bool IsEligible);

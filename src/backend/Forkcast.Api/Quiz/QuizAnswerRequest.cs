namespace Forkcast.Api.Quiz;

public sealed record QuizAnswerRequest(string? QuestionId, string? Value, List<string?>? Picks = null);

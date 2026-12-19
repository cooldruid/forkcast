namespace Forkcast.Domain.Quiz;

public sealed record QuizStep(AskedQuestion? Question, double Progress);

using Forkcast.Domain.Diagnostics;

namespace Forkcast.Domain.Quiz;

public sealed record QuizStep(AskedQuestion? Question, double Progress)
{
    public QuizTrace? Trace { get; init; }
}

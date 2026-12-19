namespace Forkcast.Domain.Quiz;

internal sealed record ScoredQuestion(AskedQuestion Question, double Gain, double Effort)
{
    public double Score => Gain / Effort;
}

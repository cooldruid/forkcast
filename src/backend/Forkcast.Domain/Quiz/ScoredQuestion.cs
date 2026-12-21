namespace Forkcast.Domain.Quiz;

internal sealed record ScoredQuestion(AskedQuestion Question, double Gain, double ConfidenceGain, double Effort)
{
    public double Score => ConfidenceGain / Effort;

    public double GainScore => Gain / Effort;
}

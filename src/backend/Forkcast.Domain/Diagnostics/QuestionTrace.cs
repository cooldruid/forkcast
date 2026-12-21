namespace Forkcast.Domain.Diagnostics;

public sealed record QuestionTrace(
    string Id,
    string Text,
    double ConfidenceGain,
    double InformationGain,
    double Effort,
    double Score,
    bool IsEligible,
    bool IsInPool);

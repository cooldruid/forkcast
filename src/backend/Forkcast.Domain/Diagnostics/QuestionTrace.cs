namespace Forkcast.Domain.Diagnostics;

public sealed record QuestionTrace(
    string Id,
    string Text,
    double Score,
    bool IsEligible,
    bool IsInPool,
    bool IsChosen);

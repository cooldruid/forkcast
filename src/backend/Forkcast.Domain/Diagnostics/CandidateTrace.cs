namespace Forkcast.Domain.Diagnostics;

public sealed record CandidateTrace(
    string Title,
    Uri Url,
    string? Query,
    string Outcome,
    string? Reason,
    double Score,
    IReadOnlyDictionary<string, string> Matched);

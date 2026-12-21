namespace Forkcast.Domain.Diagnostics;

public sealed record BatchTrace(
    BeliefTrace Belief,
    IReadOnlyList<QueryTrace> Queries,
    IReadOnlyList<CandidateTrace> Candidates);

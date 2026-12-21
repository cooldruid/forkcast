namespace Forkcast.Domain.Diagnostics;

public sealed record QueryTrace(
    string Text,
    IReadOnlyDictionary<string, string> Selections,
    double Weight,
    bool IsFallback,
    bool IsSearched,
    int Found,
    int Valid,
    int Selected);

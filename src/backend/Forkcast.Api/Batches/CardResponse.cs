using Forkcast.Domain;

namespace Forkcast.Api.Batches;

public sealed record CardResponse(string Title, string Url, string? ImageUrl, int? TotalMinutes, string Source)
{
    private const string WwwPrefix = "www.";

    public static CardResponse From(Candidate candidate) => new(
        candidate.Title,
        candidate.Url.AbsoluteUri,
        candidate.ImageUrl?.AbsoluteUri,
        candidate.TotalTime is { } time ? (int)Math.Ceiling(time.TotalMinutes) : null,
        candidate.Url.Host.StartsWith(WwwPrefix, StringComparison.Ordinal)
            ? candidate.Url.Host[WwwPrefix.Length..]
            : candidate.Url.Host);
}

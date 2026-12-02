namespace Forkcast.Domain.Tests.Selection;

internal static class Candidates
{
    public static Candidate Create(string title, string url = "https://example.com/dish") =>
        new() { Title = title, Url = new Uri(url) };
}

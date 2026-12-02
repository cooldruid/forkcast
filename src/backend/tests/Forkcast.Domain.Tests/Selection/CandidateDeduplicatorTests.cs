using Forkcast.Domain.Selection;

namespace Forkcast.Domain.Tests.Selection;

public class CandidateDeduplicatorTests
{
    private readonly CandidateDeduplicator _deduplicator = new();

    [Theory]
    [InlineData("https://example.com/dish")]
    [InlineData("https://example.com/dish/")]
    [InlineData("http://www.EXAMPLE.com/dish#reviews")]
    [InlineData("https://example.com/dish?utm_source=x")]
    public void Deduplicate_SameUrlVariants_KeepsFirst(string url)
    {
        // Arrange
        Candidate[] candidates = [Candidates.Create("First", "https://example.com/dish"), Candidates.Create("Second", url)];
        Uri[] seen = [];

        // Act
        var unique = _deduplicator.Deduplicate(candidates, seen);

        // Assert
        Assert.Equal("First", Assert.Single(unique).Title);
    }

    [Theory]
    [InlineData("https://example.com/dish?id=2")]
    [InlineData("https://example.com/other?id=1")]
    [InlineData("https://other.com/dish?id=1")]
    public void Deduplicate_DifferentPathOrQuery_KeepsBoth(string url)
    {
        // Arrange
        Candidate[] candidates = [Candidates.Create("First", "https://example.com/dish?id=1"), Candidates.Create("Second", url)];
        Uri[] seen = [];

        // Act
        var unique = _deduplicator.Deduplicate(candidates, seen);

        // Assert
        Assert.Equal(2, unique.Count);
    }

    [Fact]
    public void Deduplicate_SameNormalizedTitle_KeepsFirst()
    {
        // Arrange
        Candidate[] candidates = [Candidates.Create("Crème Lentil-Stew!", "https://a.com/1"), Candidates.Create("creme  lentil stew", "https://b.com/2")];
        Uri[] seen = [];

        // Act
        var unique = _deduplicator.Deduplicate(candidates, seen);

        // Assert
        Assert.Equal("https://a.com/1", Assert.Single(unique).Url.AbsoluteUri);
    }

    [Fact]
    public void Deduplicate_TitlesWithoutLetters_KeepsBoth()
    {
        // Arrange
        Candidate[] candidates = [Candidates.Create("!!!", "https://a.com/1"), Candidates.Create("???", "https://b.com/2")];
        Uri[] seen = [];

        // Act
        var unique = _deduplicator.Deduplicate(candidates, seen);

        // Assert
        Assert.Equal(2, unique.Count);
    }

    [Fact]
    public void Deduplicate_SeenUrl_ExcludesCandidate()
    {
        // Arrange
        Candidate[] candidates = [Candidates.Create("Seen", "https://a.com/1/"), Candidates.Create("New", "https://a.com/2")];
        Uri[] seen = [new("https://www.a.com/1")];

        // Act
        var unique = _deduplicator.Deduplicate(candidates, seen);

        // Assert
        Assert.Equal("New", Assert.Single(unique).Title);
    }

    [Fact]
    public void Deduplicate_SeenCandidateSharesTitle_KeepsUnseenOne()
    {
        // Arrange
        Candidate[] candidates = [Candidates.Create("Stew", "https://a.com/1"), Candidates.Create("Stew", "https://a.com/2")];
        Uri[] seen = [new("https://a.com/1")];

        // Act
        var unique = _deduplicator.Deduplicate(candidates, seen);

        // Assert
        Assert.Equal("https://a.com/2", Assert.Single(unique).Url.AbsoluteUri);
    }
}

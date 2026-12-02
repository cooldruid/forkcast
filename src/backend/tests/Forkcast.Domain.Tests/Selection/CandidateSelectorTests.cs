using Forkcast.Domain.Questions;
using Forkcast.Domain.Selection;

namespace Forkcast.Domain.Tests.Selection;

public class CandidateSelectorTests
{
    private readonly CandidateSelector _selector = new(
        new CandidateValidator(new QuestionCatalog { Questions = [] }),
        new CandidateRanker(),
        new CandidateDeduplicator(),
        new SelectionOptions { BatchSize = 2 });

    [Fact]
    public void Select_MoreCandidatesThanBatchSize_ReturnsBatchSize()
    {
        // Arrange
        var candidates = Enumerable.Range(1, 5).Select(i => Candidates.Create($"Dish {i}", $"https://a.com/{i}"));
        var answers = new Answers();
        Uri[] seen = [];

        // Act
        var selected = _selector.Select(candidates, answers, seen);

        // Assert
        Assert.Equal(["Dish 1", "Dish 2"], selected.Select(c => c.Title));
    }

    [Fact]
    public void Select_DuplicateTitles_KeepsBestRanked()
    {
        // Arrange
        Candidate[] candidates =
        [
            Candidates.Create("Stew", "https://a.com/1"),
            Candidates.Create("Stew", "https://b.com/1") with { Ingredients = ["spinach"] },
        ];
        var answers = new Answers { PositiveIngredients = ["spinach"] };
        Uri[] seen = [];

        // Act
        var selected = _selector.Select(candidates, answers, seen);

        // Assert
        Assert.Equal("https://b.com/1", Assert.Single(selected).Url.AbsoluteUri);
    }

    [Fact]
    public void Select_InvalidAndSeenCandidates_DoNotUseUpTheBatch()
    {
        // Arrange
        Candidate[] candidates =
        [
            Candidates.Create("Onion Stew", "https://a.com/1") with { Ingredients = ["onion"] },
            Candidates.Create("Seen Stew", "https://a.com/2"),
            Candidates.Create("Bean Stew", "https://a.com/3"),
            Candidates.Create("Pea Stew", "https://a.com/4"),
        ];
        var answers = new Answers { NegativeIngredients = ["onion"] };
        Uri[] seen = [new("https://a.com/2")];

        // Act
        var selected = _selector.Select(candidates, answers, seen);

        // Assert
        Assert.Equal(["Bean Stew", "Pea Stew"], selected.Select(c => c.Title));
    }

    [Fact]
    public void Select_NoCandidates_ReturnsEmpty()
    {
        // Arrange
        Candidate[] candidates = [];
        var answers = new Answers();
        Uri[] seen = [];

        // Act
        var selected = _selector.Select(candidates, answers, seen);

        // Assert
        Assert.Empty(selected);
    }
}

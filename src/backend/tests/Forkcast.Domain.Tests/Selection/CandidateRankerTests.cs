using Forkcast.Domain.Selection;

namespace Forkcast.Domain.Tests.Selection;

public class CandidateRankerTests
{
    private readonly CandidateRanker _ranker = new();

    [Fact]
    public void Rank_MoreWantedIngredients_RanksHigher()
    {
        // Arrange
        Candidate[] candidates =
        [
            Candidates.Create("None"),
            Candidates.Create("Spinach"),
            Candidates.Create("Both") with { Ingredients = ["spinach", "2 carrots"] },
        ];
        var answers = new Answers { PositiveIngredients = ["spinach", "carrot"] };

        // Act
        var ranked = _ranker.Rank(candidates, answers);

        // Assert
        Assert.Equal(["Both", "Spinach", "None"], ranked.Select(c => c.Title));
    }

    [Fact]
    public void Rank_EqualCandidates_KeepsSearchOrder()
    {
        // Arrange
        Candidate[] candidates = [Candidates.Create("B"), Candidates.Create("A"), Candidates.Create("C")];
        var answers = new Answers();

        // Act
        var ranked = _ranker.Rank(candidates, answers);

        // Assert
        Assert.Equal(["B", "A", "C"], ranked.Select(c => c.Title));
    }
}

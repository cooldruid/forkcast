using Forkcast.Domain.Selection;
using Forkcast.Domain.Tests.Quiz;

namespace Forkcast.Domain.Tests.Selection;

public class CandidateRankerTests
{
    private readonly CandidateRanker _ranker = new(new RelevanceScorer(new RecipeMatcher()));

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
        var ranked = _ranker.Rank(candidates, answers, TestBeliefs.Empty);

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
        var ranked = _ranker.Rank(candidates, answers, TestBeliefs.Empty);

        // Assert
        Assert.Equal(["B", "A", "C"], ranked.Select(c => c.Title));
    }

    [Fact]
    public void Rank_QueryOrder_TakesTurnsStartingWithTheFirstQuery()
    {
        // Arrange
        Candidate[] candidates =
        [
            Candidates.Create("Light 1") with { Query = "light" },
            Candidates.Create("Light 2") with { Query = "light" },
            Candidates.Create("Heavy 1") with { Query = "heavy" },
            Candidates.Create("Heavy 2") with { Query = "heavy" },
        ];

        // Act
        var ranked = _ranker.Rank(candidates, new Answers(), TestBeliefs.Empty, ["heavy", "light"]);

        // Assert
        Assert.Equal(["Heavy 1", "Light 1", "Heavy 2", "Light 2"], ranked.Select(c => c.Title));
    }

    [Fact]
    public void Rank_QueryMissingFromOrder_ComesLast()
    {
        // Arrange
        Candidate[] candidates =
        [
            Candidates.Create("Unknown") with { Query = "unknown" },
            Candidates.Create("Planned") with { Query = "planned" },
        ];

        // Act
        var ranked = _ranker.Rank(candidates, new Answers(), TestBeliefs.Empty, ["planned"]);

        // Assert
        Assert.Equal(["Planned", "Unknown"], ranked.Select(c => c.Title));
    }

    [Fact]
    public void Rank_HigherRelevanceScore_RanksFirst()
    {
        // Arrange
        var belief = TestBeliefs.Create(ScoringCatalog.Create(), new() { ["format"] = [8, 1, 1], ["main"] = [8, 1, 1] });
        Candidate[] candidates =
        [
            Candidates.Create("Cake"),
            Candidates.Create("Lentil Stew"),
            Candidates.Create("Lentil Soup"),
        ];

        // Act
        var ranked = _ranker.Rank(candidates, new Answers(), belief);

        // Assert
        Assert.Equal(["Lentil Soup", "Lentil Stew", "Cake"], ranked.Select(c => c.Title));
    }

    [Fact]
    public void Rank_WantedIngredients_OutrankRelevanceScore()
    {
        // Arrange
        var belief = TestBeliefs.Create(ScoringCatalog.Create(), new() { ["format"] = [8, 1, 1], ["main"] = [8, 1, 1] });
        Candidate[] candidates =
        [
            Candidates.Create("Lentil Soup"),
            Candidates.Create("Spinach Cake"),
        ];
        var answers = new Answers { PositiveIngredients = ["spinach"] };

        // Act
        var ranked = _ranker.Rank(candidates, answers, belief);

        // Assert
        Assert.Equal(["Spinach Cake", "Lentil Soup"], ranked.Select(c => c.Title));
    }

    [Fact]
    public void Rank_NoOpinions_KeepsTheTurnTakingOrder()
    {
        // Arrange
        var belief = TestBeliefs.Create(ScoringCatalog.Create());
        Candidate[] candidates =
        [
            Candidates.Create("Light 1") with { Query = "light" },
            Candidates.Create("Light 2 Soup") with { Query = "light" },
            Candidates.Create("Heavy 1") with { Query = "heavy" },
            Candidates.Create("Heavy 2") with { Query = "heavy" },
        ];

        // Act
        var ranked = _ranker.Rank(candidates, new Answers(), belief, ["heavy", "light"]);

        // Assert
        Assert.Equal(["Heavy 1", "Light 1", "Heavy 2", "Light 2 Soup"], ranked.Select(c => c.Title));
    }

    [Fact]
    public void Rank_SameInput_GivesSameOrder()
    {
        // Arrange
        var belief = TestBeliefs.Create(ScoringCatalog.Create(), new() { ["format"] = [8, 1, 1], ["main"] = [5, 5, 1] });
        Candidate[] candidates =
        [
            Candidates.Create("Lentil Stew"),
            Candidates.Create("Tofu Stew"),
            Candidates.Create("Lentil Soup"),
            Candidates.Create("Tofu Soup"),
        ];

        // Act
        var first = _ranker.Rank(candidates, new Answers(), belief);
        var second = _ranker.Rank(candidates, new Answers(), belief);

        // Assert
        Assert.Equal(first.Select(c => c.Title), second.Select(c => c.Title));
    }
}

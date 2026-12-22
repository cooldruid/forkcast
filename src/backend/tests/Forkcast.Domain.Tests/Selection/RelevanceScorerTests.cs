using Forkcast.Domain.Selection;
using Forkcast.Domain.Tests.Quiz;

namespace Forkcast.Domain.Tests.Selection;

public class RelevanceScorerTests
{
    private readonly RelevanceScorer _scorer = new(new RecipeMatcher());

    [Fact]
    public void Score_MatchInCertainDimension_BeatsMatchInUncertainDimension()
    {
        // Arrange
        var belief = TestBeliefs.Create(ScoringCatalog.Create(), new() { ["format"] = [96, 2, 2], ["main"] = [5, 5, 0] });

        // Act
        var certain = _scorer.Score(Candidates.Create("Soup"), belief);
        var uncertain = _scorer.Score(Candidates.Create("Lentils"), belief);

        // Assert
        Assert.True(certain > uncertain, $"certain {certain}, uncertain {uncertain}");
    }

    [Fact]
    public void Score_MatchInEveryDimension_IsOne()
    {
        // Arrange
        var belief = TestBeliefs.Create(ScoringCatalog.Create(), new() { ["format"] = [8, 1, 1], ["main"] = [1, 8, 1] });

        // Act
        var score = _scorer.Score(Candidates.Create("Tofu Soup"), belief);

        // Assert
        Assert.Equal(1, score, 9);
    }

    [Fact]
    public void Score_NoMatchInDimensionWithoutAny_IsZero()
    {
        // Arrange
        var belief = TestBeliefs.Create(ScoringCatalog.Create(), new() { ["main"] = [8, 1, 0] });

        // Act
        var score = _scorer.Score(Candidates.Create("Chocolate Cake"), belief);

        // Assert
        Assert.Equal(0, score);
    }

    [Fact]
    public void Score_NoMatchInDimension_ScoresTheProbabilityOfAnyOverTheLikeliestValue()
    {
        // Arrange
        var belief = TestBeliefs.Create(ScoringCatalog.Create(), new() { ["format"] = [8, 1, 1] });

        // Act
        var score = _scorer.Score(Candidates.Create("Chocolate Cake"), belief);

        // Assert
        Assert.Equal(0.125, score, 9);
    }

    [Fact]
    public void Score_RecipeNamingNoFormat_BeatsRecipeNamingAnUnlikelyFormat()
    {
        // Arrange
        var belief = TestBeliefs.Create(ScoringCatalog.Create(), new() { ["format"] = [1, 1, 8], ["main"] = [8, 1, 1] });

        // Act
        var tacos = _scorer.Score(Candidates.Create("Tacos"), belief);
        var tortillaSoup = _scorer.Score(Candidates.Create("Tortilla Soup"), belief);

        // Assert
        Assert.True(tacos > tortillaSoup, $"tacos {tacos}, soup {tortillaSoup}");
    }

    [Fact]
    public void Score_ExplicitMatchLowerThanAny_KeepsItsOwnRatio()
    {
        // Arrange
        var belief = TestBeliefs.Create(ScoringCatalog.Create(), new() { ["format"] = [1, 1, 8] });

        // Act
        var score = _scorer.Score(Candidates.Create("Soup"), belief);

        // Assert
        Assert.Equal(0.125, score, 9);
    }

    [Fact]
    public void Score_IngredientOnlyMatchBelowAny_ScoresAsUnmatched()
    {
        // Arrange
        var belief = TestBeliefs.Create(ScoringCatalog.Create(), new() { ["main"] = [1, 1, 8] });
        var candidate = Candidates.Create("Hearty Dish") with { Ingredients = ["lentils"] };

        // Act
        var score = _scorer.Score(candidate, belief);

        // Assert
        Assert.Equal(1, score, 9);
    }

    [Fact]
    public void Score_IngredientMatch_CountsHalfOfATitleMatch()
    {
        // Arrange
        var catalog = ScoringCatalog.Create();
        var belief = TestBeliefs.Create(catalog, new() { ["main"] = [8, 1, 0] });
        var inTitle = Candidates.Create("Lentil Dish");
        var inIngredients = Candidates.Create("Hearty Dish") with { Ingredients = ["lentils"] };

        // Act
        var titleScore = _scorer.Score(inTitle, belief);
        var ingredientScore = _scorer.Score(inIngredients, belief);

        // Assert
        Assert.Equal(titleScore / 2, ingredientScore, 9);
    }

    [Fact]
    public void Score_IngredientMatchWithoutMatchIngredients_ScoresAsUnmatched()
    {
        // Arrange
        var belief = TestBeliefs.Create(ScoringCatalog.Create(matchIngredients: false), new() { ["main"] = [8, 1, 1] });
        var candidate = Candidates.Create("Hearty Dish") with { Ingredients = ["lentils"] };

        // Act
        var score = _scorer.Score(candidate, belief);

        // Assert
        Assert.Equal(0.125, score, 9);
    }

    [Fact]
    public void Score_DimensionLeaningToAny_BarelyCounts()
    {
        // Arrange
        var belief = TestBeliefs.Create(ScoringCatalog.Create(), new() { ["format"] = [3, 1, 96], ["main"] = [9, 1, 0] });

        // Act
        var formatMatch = _scorer.Score(Candidates.Create("Soup"), belief);
        var mainMatch = _scorer.Score(Candidates.Create("Lentil Soup"), belief);

        // Assert
        Assert.True(formatMatch < 0.05, $"format {formatMatch}");
        Assert.True(mainMatch > 0.9, $"main {mainMatch}");
    }

    [Fact]
    public void Score_NoOpinions_IsZeroForEveryRecipe()
    {
        // Arrange
        var belief = TestBeliefs.Create(ScoringCatalog.Create());

        // Act
        var scores = new[] { "Lentil Soup", "Tofu Salad", "Cake" }.Select(t => _scorer.Score(Candidates.Create(t), belief));

        // Assert
        Assert.All(scores, s => Assert.Equal(0, s));
    }
}

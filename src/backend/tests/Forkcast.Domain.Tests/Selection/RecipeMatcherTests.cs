using Forkcast.Domain.Selection;
using Forkcast.Domain.Tests.Quiz;

namespace Forkcast.Domain.Tests.Selection;

public class RecipeMatcherTests
{
    private readonly RecipeMatcher _matcher = new();

    [Fact]
    public void Match_TitleMentionsOptions_ReturnsOnePerDimension()
    {
        // Arrange
        var belief = TestBeliefs.Create(ScoringCatalog.Create());
        var candidate = Candidates.Create("Lentil Soup");

        // Act
        var matches = _matcher.Match(candidate, belief);

        // Assert
        Assert.Equal(["format:soup", "main:lentils"], matches.Select(m => $"{m.Dimension.Question.Id}:{m.Option.Id}"));
    }

    [Fact]
    public void Match_SeveralOptionsInOneDimension_ReturnsTheMostProbable()
    {
        // Arrange
        var belief = TestBeliefs.Create(ScoringCatalog.Create(), new() { ["main"] = [1, 3, 1] });
        var candidate = Candidates.Create("Lentil Tofu Stew");

        // Act
        var matches = _matcher.Match(candidate, belief);

        // Assert
        Assert.Equal("tofu", Assert.Single(matches).Option.Id);
    }

    [Fact]
    public void Match_OptionWithZeroProbability_NeverMatches()
    {
        // Arrange
        var belief = TestBeliefs.Create(ScoringCatalog.Create(), new() { ["main"] = [0, 1, 1] });
        var candidate = Candidates.Create("Lentil Stew");

        // Act
        var matches = _matcher.Match(candidate, belief);

        // Assert
        Assert.Empty(matches);
    }

    [Fact]
    public void Match_IngredientOnlyMatch_CountsHalf()
    {
        // Arrange
        var belief = TestBeliefs.Create(ScoringCatalog.Create(), new() { ["main"] = [1, 1, 0] });
        var candidate = Candidates.Create("Hearty Dish") with { Ingredients = ["1 cup lentils"] };

        // Act
        var matches = _matcher.Match(candidate, belief);

        // Assert
        var match = Assert.Single(matches);
        Assert.Equal(0.25, match.Strength, 9);
    }

    [Fact]
    public void Match_IngredientOnlyMatchForDimensionWithoutMatchIngredients_DoesNotMatch()
    {
        // Arrange
        var belief = TestBeliefs.Create(ScoringCatalog.Create(matchIngredients: false));
        var candidate = Candidates.Create("Hearty Dish") with { Ingredients = ["1 cup lentils"] };

        // Act
        var matches = _matcher.Match(candidate, belief);

        // Assert
        Assert.Empty(matches);
    }

    [Fact]
    public void Match_CuisineCategoryAndKeywords_AreSearched()
    {
        // Arrange
        var belief = TestBeliefs.Create(ScoringCatalog.Create());
        var candidate = Candidates.Create("Dinner") with { Category = ["soup"], Keywords = ["tofu"] };

        // Act
        var matches = _matcher.Match(candidate, belief);

        // Assert
        Assert.Equal(["soup", "tofu"], matches.Select(m => m.Option.Id));
    }

    [Fact]
    public void Match_TimeDimension_IsNotMatched()
    {
        // Arrange
        var belief = TestBeliefs.Create(ScoringCatalog.Create());
        var candidate = Candidates.Create("Quick Dish");

        // Act
        var matches = _matcher.Match(candidate, belief);

        // Assert
        Assert.Empty(matches);
    }
}

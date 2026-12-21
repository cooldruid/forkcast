using Forkcast.Domain.Questions;
using Forkcast.Domain.Quiz;

namespace Forkcast.Domain.Tests.Quiz;

public class HypothesisSpaceTests
{
    [Fact]
    public void Hypotheses_MinTermsTwo_KeepsOnlyCombinationsWithBothRelevanceDimensions()
    {
        // Arrange
        var options = new QuizOptions { MinTerms = 2 };

        // Act
        var space = new HypothesisSpace(TestQuiz.Catalog, options);

        // Assert
        Assert.Equal(8, space.Hypotheses.Count);
        Assert.All(space.Hypotheses, h => Assert.True(h.Selections.ContainsKey("format") && h.Selections.ContainsKey("main")));
    }

    [Fact]
    public void Hypotheses_MinTermsZero_KeepsEveryCombination()
    {
        // Arrange
        var options = new QuizOptions { MinTerms = 0 };

        // Act
        var space = new HypothesisSpace(TestQuiz.Catalog, options);

        // Assert
        Assert.Equal(18, space.Hypotheses.Count);
    }

    [Fact]
    public void Hypotheses_TimeDimension_DoesNotCountAsTerm()
    {
        // Arrange
        var options = new QuizOptions { MinTerms = 1 };

        // Act
        var space = new HypothesisSpace(TestQuiz.Catalog, options);

        // Assert
        Assert.Equal(16, space.Hypotheses.Count);
        Assert.DoesNotContain(space.Hypotheses, h => h.Selections.Keys.SequenceEqual(["time"]));
    }

    [Fact]
    public void Hypotheses_OptionAndAnyPriors_AreMultiplied()
    {
        // Arrange
        var soup = TestQuiz.Catalog.Questions[0].Options[0] with { Prior = 3 };
        var catalog = TestQuiz.Catalog with
        {
            Questions = [TestQuiz.Catalog.Questions[0] with { Options = [soup] }, .. TestQuiz.Catalog.Questions.Skip(1)],
        };

        // Act
        var space = new HypothesisSpace(catalog, new QuizOptions { MinTerms = 2 });

        // Assert
        var hypothesis = Assert.Single(space.Hypotheses, h => h.Contains("main", "tofu") && !h.Selections.ContainsKey("time"));
        Assert.Equal(12, hypothesis.Prior);
    }

    [Fact]
    public void Constructor_MinTermsAboveRelevanceDimensions_Throws()
    {
        // Arrange
        var options = new QuizOptions { MinTerms = 3 };

        // Act
        var exception = Record.Exception(() => new HypothesisSpace(TestQuiz.Catalog, options));

        // Assert
        Assert.IsType<InvalidOperationException>(exception);
    }

    [Fact]
    public void Constructor_TooManyCombinations_Throws()
    {
        // Arrange
        var options = Enumerable.Range(0, 40).Select(i => TestQuiz.Option($"o{i}")).ToList();
        var catalog = new QuestionCatalog
        {
            Questions = [.. Enumerable.Range(0, 3).Select(i => new Question
            {
                Id = $"q{i}",
                QueryPosition = i,
                DropOrder = i,
                Options = options,
            })],
        };

        // Act
        var exception = Record.Exception(() => new HypothesisSpace(catalog, new QuizOptions()));

        // Assert
        Assert.IsType<InvalidOperationException>(exception);
    }

    [Fact]
    public void GetTraitValues_SomeOptionsDefineTrait_ReturnsMeanOfDefinedValues()
    {
        // Arrange
        var space = new HypothesisSpace(TestQuiz.Catalog, new QuizOptions { MinTerms = 2 });

        // Act
        var values = space.GetTraitValues("warm");

        // Assert
        var soupLentils = space.Hypotheses.Index().First(h => h.Item.Contains("format", "soup") && h.Item.Contains("main", "lentils"));
        var soupTofu = space.Hypotheses.Index().First(h => h.Item.Contains("format", "soup") && h.Item.Contains("main", "tofu"));
        Assert.Equal(0.8, values[soupLentils.Index], 9);
        Assert.Equal(0.9, values[soupTofu.Index], 9);
    }

    [Fact]
    public void GetTraitValues_TraitNoOptionDefines_ReturnsHalf()
    {
        // Arrange
        var space = new HypothesisSpace(TestQuiz.Catalog, new QuizOptions { MinTerms = 2 });

        // Act
        var values = space.GetTraitValues("spicy");

        // Assert
        Assert.All(values, v => Assert.Equal(0.5, v));
    }

    [Fact]
    public void QueryKeys_MinTermsOne_ListsEveryNonEmptySubsetOfRelevanceSelections()
    {
        // Arrange
        var options = new QuizOptions { MinTerms = 1 };

        // Act
        var space = new HypothesisSpace(TestQuiz.Catalog, options);

        // Assert
        var hypothesis = space.Hypotheses.Single(h =>
            h.Contains("format", "soup") && h.Contains("main", "lentils") && h.Contains("time", "quick"));
        Assert.Equal(["format:soup", "main:lentils", "format:soup|main:lentils"], hypothesis.QueryKeys);
    }

    [Fact]
    public void QueryKeys_MinTermsTwo_ListsOnlySubsetsWithTwoTerms()
    {
        // Arrange
        var options = new QuizOptions { MinTerms = 2 };

        // Act
        var space = new HypothesisSpace(TestQuiz.Catalog, options);

        // Assert
        Assert.All(space.Hypotheses, h => Assert.Equal(
            [$"format:{h.Selections["format"].Id}|main:{h.Selections["main"].Id}"], h.QueryKeys));
    }
}

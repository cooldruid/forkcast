using Forkcast.Domain.Quiz;

namespace Forkcast.Domain.Tests.Quiz;

public class QuizOptionsTests
{
    [Fact]
    public void GetErrors_Defaults_ReturnsEmpty()
    {
        // Arrange
        var options = new QuizOptions();

        // Act
        var errors = options.GetErrors();

        // Assert
        Assert.Empty(errors);
    }

    [Fact]
    public void GetErrors_InvalidValues_ReturnsErrorForEach()
    {
        // Arrange
        var options = new QuizOptions { MaxQuestions = 0, LikeFactor = 0, AnswerNoise = 0.5, PlanSharpness = 0 };

        // Act
        var errors = options.GetErrors();

        // Assert
        Assert.Equal(4, errors.Count);
    }

    [Fact]
    public void GetErrors_InvalidDimensionSettings_ReturnsErrorForEach()
    {
        // Arrange
        var options = new QuizOptions { MaxTraitQuestions = 0, QuestionsAfterYes = 0, ShortlistSize = 0 };

        // Act
        var errors = options.GetErrors();

        // Assert
        Assert.Equal(3, errors.Count);
    }

    [Fact]
    public void GetErrors_InvalidSpreadSettings_ReturnsErrorForEach()
    {
        // Arrange
        var options = new QuizOptions { MaxShortlistSize = 0, MaxQueriesPerOption = 0, LikedQueries = -1 };

        // Act
        var errors = options.GetErrors();

        // Assert
        Assert.Equal(3, errors.Count);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void GetErrors_NonPositiveOptionYesBoost_ReturnsError(double boost)
    {
        // Arrange
        var options = new QuizOptions { OptionYesBoost = boost };

        // Act
        var errors = options.GetErrors();

        // Assert
        Assert.Single(errors);
    }
}

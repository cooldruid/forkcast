using Forkcast.Domain.Questions;

namespace Forkcast.Domain.Tests.Questions;

public class QuestionCatalogTests
{
    private static readonly Question Valid = new()
    {
        Id = "format",
        Text = "What kind of dish?",
        QueryPosition = 1,
        DropOrder = 1,
        Options = [new AnswerOption { Id = "soup", Label = "Soup", Terms = ["soup"] }],
    };

    [Fact]
    public void GetErrors_ValidCatalog_ReturnsEmpty()
    {
        // Arrange
        var catalog = new QuestionCatalog { Questions = [Valid] };

        // Act
        var errors = catalog.GetErrors();

        // Assert
        Assert.Empty(errors);
    }

    [Fact]
    public void GetErrors_NoQuestions_ReturnsError()
    {
        // Arrange
        var catalog = new QuestionCatalog { Questions = [] };

        // Act
        var errors = catalog.GetErrors();

        // Assert
        Assert.Single(errors);
    }

    [Fact]
    public void GetErrors_SameQuestionTwice_ReportsIdQueryPositionAndDropOrder()
    {
        // Arrange
        var catalog = new QuestionCatalog { Questions = [Valid, Valid] };

        // Act
        var errors = catalog.GetErrors();

        // Assert
        Assert.Equal(3, errors.Count);
        Assert.All(errors, error => Assert.StartsWith("Duplicate", error));
    }

    [Fact]
    public void GetErrors_QuestionWithoutOptions_ReturnsError()
    {
        // Arrange
        var catalog = new QuestionCatalog { Questions = [Valid with { Options = [] }] };

        // Act
        var errors = catalog.GetErrors();

        // Assert
        Assert.Contains("no options", Assert.Single(errors));
    }

    [Fact]
    public void GetErrors_BlankQuestionText_ReturnsError()
    {
        // Arrange
        var catalog = new QuestionCatalog { Questions = [Valid with { Text = " " }] };

        // Act
        var errors = catalog.GetErrors();

        // Assert
        Assert.Contains("blank", Assert.Single(errors));
    }

    [Fact]
    public void GetErrors_DuplicateOptionIds_ReturnsError()
    {
        // Arrange
        var catalog = new QuestionCatalog
        {
            Questions = [Valid with { Options = [Valid.Options[0], Valid.Options[0]] }],
        };

        // Act
        var errors = catalog.GetErrors();

        // Assert
        Assert.Contains("Duplicate option id", Assert.Single(errors));
    }

    [Theory]
    [InlineData]
    [InlineData("soup", " ")]
    public void GetErrors_OptionWithoutUsableTerms_ReturnsError(params string[] terms)
    {
        // Arrange
        var option = Valid.Options[0] with { Terms = terms };
        var catalog = new QuestionCatalog { Questions = [Valid with { Options = [option] }] };

        // Act
        var errors = catalog.GetErrors();

        // Assert
        Assert.Contains("term", Assert.Single(errors));
    }

    [Fact]
    public void GetErrors_BlankBaseTerm_ReturnsError()
    {
        // Arrange
        var catalog = new QuestionCatalog { BaseTerms = [" "], Questions = [Valid] };

        // Act
        var errors = catalog.GetErrors();

        // Assert
        Assert.Contains("baseTerms", Assert.Single(errors));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void GetErrors_NonPositiveMaxMinutes_ReturnsError(int maxMinutes)
    {
        // Arrange
        var option = Valid.Options[0] with { MaxMinutes = maxMinutes };
        var catalog = new QuestionCatalog { Questions = [Valid with { Options = [option] }] };

        // Act
        var errors = catalog.GetErrors();

        // Assert
        Assert.Contains("maxMinutes", Assert.Single(errors));
    }
}

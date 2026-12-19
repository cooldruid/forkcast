using Forkcast.Domain.Questions;

namespace Forkcast.Domain.Tests.Questions;

public class QuestionCatalogTests
{
    private static readonly Question Valid = new()
    {
        Id = "format",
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
    public void GetErrors_BlankQuestionId_ReturnsError()
    {
        // Arrange
        var catalog = new QuestionCatalog { Questions = [Valid with { Id = " " }] };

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

    [Theory]
    [InlineData(-0.1)]
    [InlineData(1.1)]
    public void GetErrors_TraitValueOutsideUnitRange_ReturnsError(double value)
    {
        // Arrange
        var option = Valid.Options[0] with { Traits = new Dictionary<string, double> { ["warm"] = value } };
        var catalog = new QuestionCatalog { Questions = [Valid with { Options = [option] }] };

        // Act
        var errors = catalog.GetErrors();

        // Assert
        Assert.Contains("trait value", Assert.Single(errors));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void GetErrors_NonPositivePrior_ReturnsError(double prior)
    {
        // Arrange
        var option = Valid.Options[0] with { Prior = prior };
        var catalog = new QuestionCatalog { Questions = [Valid with { Options = [option] }] };

        // Act
        var errors = catalog.GetErrors();

        // Assert
        Assert.Contains("prior", Assert.Single(errors));
    }

    [Fact]
    public void GetErrors_NonPositiveAnyPrior_ReturnsError()
    {
        // Arrange
        var catalog = new QuestionCatalog { Questions = [Valid with { AnyPrior = 0 }] };

        // Act
        var errors = catalog.GetErrors();

        // Assert
        Assert.Contains("anyPrior", Assert.Single(errors));
    }

    [Fact]
    public void GetErrors_NonPositiveQuestionEffort_ReturnsError()
    {
        // Arrange
        var catalog = new QuestionCatalog { Questions = [Valid with { Effort = 0 }] };

        // Act
        var errors = catalog.GetErrors();

        // Assert
        Assert.Contains("effort", Assert.Single(errors));
    }

    [Fact]
    public void GetErrors_BlankOptionText_ReturnsError()
    {
        // Arrange
        var option = Valid.Options[0] with { Text = " " };
        var catalog = new QuestionCatalog { Questions = [Valid with { Options = [option] }] };

        // Act
        var errors = catalog.GetErrors();

        // Assert
        Assert.Contains("blank text", Assert.Single(errors));
    }

    [Fact]
    public void GetErrors_ValidTraitQuestion_ReturnsEmpty()
    {
        // Arrange
        var catalog = CreateWithTraitQuestions(new TraitQuestion { Id = "warm", Text = "Warm?", Trait = "warm" });

        // Act
        var errors = catalog.GetErrors();

        // Assert
        Assert.Empty(errors);
    }

    [Fact]
    public void GetErrors_DuplicateTraitQuestionIds_ReturnsError()
    {
        // Arrange
        var question = new TraitQuestion { Id = "warm", Text = "Warm?", Trait = "warm" };
        var catalog = CreateWithTraitQuestions(question, question);

        // Act
        var errors = catalog.GetErrors();

        // Assert
        Assert.Contains("Duplicate trait question id", Assert.Single(errors));
    }

    [Fact]
    public void GetErrors_TraitQuestionWithOptionQuestionId_ReturnsError()
    {
        // Arrange
        var catalog = CreateWithTraitQuestions(new TraitQuestion { Id = "format:soup", Text = "Warm?", Trait = "warm" });

        // Act
        var errors = catalog.GetErrors();

        // Assert
        Assert.Contains("same id", Assert.Single(errors));
    }

    [Fact]
    public void GetErrors_TraitQuestionWithUndefinedTrait_ReturnsError()
    {
        // Arrange
        var catalog = CreateWithTraitQuestions(new TraitQuestion { Id = "spicy", Text = "Spicy?", Trait = "spicy" });

        // Act
        var errors = catalog.GetErrors();

        // Assert
        Assert.Contains("no option defines", Assert.Single(errors));
    }

    [Fact]
    public void GetErrors_NonPositiveTraitQuestionEffort_ReturnsError()
    {
        // Arrange
        var catalog = CreateWithTraitQuestions(
            new TraitQuestion { Id = "warm", Text = "Warm?", Trait = "warm", Effort = -1 });

        // Act
        var errors = catalog.GetErrors();

        // Assert
        Assert.Contains("effort", Assert.Single(errors));
    }

    private static QuestionCatalog CreateWithTraitQuestions(params TraitQuestion[] traitQuestions)
    {
        var option = Valid.Options[0] with { Traits = new Dictionary<string, double> { ["warm"] = 0.9 } };
        return new QuestionCatalog { Questions = [Valid with { Options = [option] }], TraitQuestions = traitQuestions };
    }

    [Fact]
    public void GetOptionQuestions_OptionWithAndWithoutText_UsesTextOrLabel()
    {
        // Arrange
        var options = new[]
        {
            Valid.Options[0],
            new AnswerOption { Id = "stew", Label = "Stew", Text = "A hearty stew?", Terms = ["stew"] },
        };
        var catalog = new QuestionCatalog { Questions = [Valid with { Options = options }] };

        // Act
        var questions = catalog.GetOptionQuestions().ToList();

        // Assert
        Assert.Equal(["format:soup", "format:stew"], questions.Select(q => q.Id));
        Assert.Equal(["Soup?", "A hearty stew?"], questions.Select(q => q.Text));
    }
}

using Forkcast.Domain.Questions;
using Forkcast.Domain.Quiz;

namespace Forkcast.Domain.Tests.Quiz;

public class QuizStatusCalculatorTests
{
    private static readonly QuestionCatalog WideCatalog = new()
    {
        Questions =
        [
            new Question
            {
                Id = "main",
                QueryPosition = 1,
                DropOrder = 1,
                AnyPrior = 1,
                Options = [.. Enumerable.Range(0, 8).Select(i => TestQuiz.Option($"o{i}"))],
            },
        ],
    };

    private static QuizStatus Calculate(params (string QuestionId, string Value)[] answers) =>
        Calculate(TestQuiz.Catalog, answers);

    private static QuizStatus Calculate(QuestionCatalog catalog, (string QuestionId, string Value)[] answers)
    {
        var options = new QuizOptions();
        var evidence = new Evidence { Answers = [.. answers.Select(a => new QuizAnswer(a.QuestionId, a.Value))] };
        var belief = new TasteCalculator(catalog, options).Calculate(evidence);

        return new QuizStatusCalculator(catalog, options).Calculate(evidence, belief);
    }

    private static (string QuestionId, string Value)[] Options(int from, int count, string value) =>
        [.. Enumerable.Range(from, count).Select(i => ($"main:o{i}", value))];

    [Theory]
    [InlineData(7, false)]
    [InlineData(8, true)]
    public void Calculate_DimensionWithoutYes_IsSettledOnlyWhenOptionsRunOut(int asked, bool expected)
    {
        // Arrange
        var answers = Options(0, asked, AnswerValues.DontKnow);

        // Act
        var status = Calculate(WideCatalog, answers);

        // Assert
        var main = status.Dimensions.Single();
        Assert.False(main.HasYes);
        Assert.Equal(expected, main.IsSettled);
    }

    [Theory]
    [InlineData(AnswerValues.Yes, 4, false)]
    [InlineData(AnswerValues.Yes, 5, true)]
    [InlineData(AnswerValues.No, 4, false)]
    [InlineData(AnswerValues.No, 5, true)]
    [InlineData(AnswerValues.DontKnow, 5, true)]
    public void Calculate_QuestionsAfterFirstYes_SettlesAfterFive(string value, int askedAfter, bool expected)
    {
        // Arrange
        (string, string)[] answers =
        [
            ("main:o0", AnswerValues.No),
            ("main:o1", AnswerValues.Yes),
            .. Options(2, askedAfter, value),
        ];

        // Act
        var status = Calculate(WideCatalog, answers);

        // Assert
        var main = status.Dimensions.Single();
        Assert.True(main.HasYes);
        Assert.Equal(askedAfter, main.QuestionsAskedAfterYes);
        Assert.Equal(expected, main.IsSettled);
    }

    [Fact]
    public void Calculate_MixedAnswers_CountsTraitsAndOptionsPerDimension()
    {
        // Arrange
        (string, string)[] answers =
        [
            ("warm", AnswerValues.Yes),
            ("main:tofu", AnswerValues.DontKnow),
            ("main:tofu", AnswerValues.DontKnow),
            ("unknown", AnswerValues.Yes),
        ];

        // Act
        var status = Calculate(answers);

        // Assert
        Assert.Equal(2, status.AnswerCount);
        Assert.Equal(1, status.TraitCount);
        Assert.Equal(1, status.Dimensions.Single(d => d.Dimension.Id == "main").QuestionsAsked);
    }

    [Fact]
    public void Calculate_DimensionWithMaxMinutesOption_IsNotARelevanceDimension()
    {
        // Arrange
        (string, string)[] answers = [];

        // Act
        var status = Calculate(answers);

        // Assert
        Assert.Equal(["format", "main"], status.Dimensions.Where(d => d.IsRelevance).Select(d => d.Dimension.Id));
        Assert.True(status.Dimensions.Single(d => d.Dimension.Id == "time").IsSettled);
    }

    [Fact]
    public void Calculate_OptionRuledOut_IsNotAskable()
    {
        // Arrange
        (string, string)[] answers = [("main:tofu", AnswerValues.No)];

        // Act
        var status = Calculate(answers);

        // Assert
        Assert.Equal(["lentils"], status.Dimensions.Single(d => d.Dimension.Id == "main").AskableOptions.Select(o => o.Option.Id));
    }
}

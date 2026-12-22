using Forkcast.Domain.Questions;
using Forkcast.Domain.Quiz;

namespace Forkcast.Domain.Tests.Quiz;

public class QuizStatusCalculatorTests
{
    private static QuizStatus Calculate(params (string QuestionId, string Value)[] answers)
    {
        var options = new QuizOptions();
        var evidence = new Evidence { Answers = [.. answers.Select(a => new QuizAnswer(a.QuestionId, a.Value))] };
        var belief = new TasteCalculator(TestQuiz.Catalog, options).Calculate(evidence);

        return new QuizStatusCalculator(TestQuiz.Catalog, options).Calculate(evidence, belief);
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

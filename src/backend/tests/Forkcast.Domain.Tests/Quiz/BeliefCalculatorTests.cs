using Forkcast.Domain.Quiz;

namespace Forkcast.Domain.Tests.Quiz;

public class BeliefCalculatorTests
{
    private readonly BeliefCalculator _calculator = TestQuiz.CreateCalculator();

    private static Evidence Answered(string questionId, string value) =>
        new() { Answers = [new QuizAnswer(questionId, value)] };

    [Fact]
    public void Calculate_NoEvidence_ReturnsNormalizedPriors()
    {
        // Arrange
        var evidence = new Evidence();

        // Act
        var belief = _calculator.Calculate(evidence);

        // Assert
        var total = belief.Hypotheses.Sum(h => h.Prior);
        Assert.Equal(belief.Hypotheses.Select(h => h.Prior / total), belief.Weights);
        Assert.Equal(1, belief.Weights.Sum(), 9);
    }

    [Fact]
    public void Calculate_TraitYes_RaisesHighTraitHypotheses()
    {
        // Arrange
        var evidence = Answered("warm", AnswerValues.Yes);

        // Act
        var belief = _calculator.Calculate(evidence);

        // Assert
        Assert.True(TestQuiz.WeightOf(belief, "format", "soup") > 0.7);
    }

    [Fact]
    public void Calculate_TraitNo_LowersHighTraitHypotheses()
    {
        // Arrange
        var evidence = Answered("warm", AnswerValues.No);

        // Act
        var belief = _calculator.Calculate(evidence);

        // Assert
        Assert.True(TestQuiz.WeightOf(belief, "format", "soup") < 0.3);
    }

    [Theory]
    [InlineData("warm", AnswerValues.DontCare)]
    [InlineData("spicy", AnswerValues.Yes)]
    [InlineData("light", AnswerValues.No)]
    public void Calculate_DontCareOrTraitWithoutSpread_ChangesNothing(string questionId, string value)
    {
        // Arrange
        var evidence = Answered(questionId, value);

        // Act
        var belief = _calculator.Calculate(evidence);

        // Assert
        var expected = _calculator.Calculate(new Evidence());
        Assert.Equal(expected.Weights, belief.Weights, (a, b) => Math.Abs(a - b) < 1e-12);
    }

    [Fact]
    public void Calculate_DirectChoice_KeepsOnlyThatOption()
    {
        // Arrange
        var evidence = Answered("main", "tofu");

        // Act
        var belief = _calculator.Calculate(evidence);

        // Assert
        Assert.Equal(1, TestQuiz.WeightOf(belief, "main", "tofu"), 9);
    }

    [Theory]
    [InlineData(AnswerValues.Yes, 1)]
    [InlineData(AnswerValues.No, 0)]
    public void Calculate_SingleOptionYesOrNo_KeepsHypothesesWithOrWithoutIt(string value, double expected)
    {
        // Arrange
        var evidence = Answered("time", value);

        // Act
        var belief = _calculator.Calculate(evidence);

        // Assert
        Assert.Equal(expected, TestQuiz.WeightOf(belief, "time", "quick"), 9);
    }

    [Fact]
    public void Calculate_AvoidedIngredient_RemovesMatchingHypotheses()
    {
        // Arrange
        var evidence = new Evidence { NegativeIngredients = ["Lentil"] };

        // Act
        var belief = _calculator.Calculate(evidence);

        // Assert
        Assert.Equal(0, TestQuiz.WeightOf(belief, "main", "lentils"));
    }

    [Fact]
    public void Calculate_WantedIngredient_BoostsMatchingHypotheses()
    {
        // Arrange
        var evidence = new Evidence { PositiveIngredients = ["tofu"] };

        // Act
        var belief = _calculator.Calculate(evidence);

        // Assert
        var before = _calculator.Calculate(new Evidence());
        var ratio = TestQuiz.WeightOf(belief, "main", "tofu") / TestQuiz.WeightOf(belief, "main", "lentils");
        var priorRatio = TestQuiz.WeightOf(before, "main", "tofu") / TestQuiz.WeightOf(before, "main", "lentils");
        Assert.Equal(3 * priorRatio, ratio, 9);
    }

    [Theory]
    [InlineData(true, 1.5)]
    [InlineData(false, 0.85)]
    public void Calculate_SwipeFeedback_ScalesHypothesesWithTheCardsOptions(bool liked, double expectedRatio)
    {
        // Arrange
        var evidence = new Evidence
        {
            Feedback = [new SwipeFeedback(new Dictionary<string, string> { ["format"] = "soup" }, liked)],
        };

        // Act
        var belief = _calculator.Calculate(evidence);

        // Assert
        var ratio = TestQuiz.WeightOf(belief, "format", "soup") / TestQuiz.WeightOf(belief, "format", "salad");
        Assert.Equal(expectedRatio, ratio, 9);
    }

    [Fact]
    public void Calculate_UnknownIdsAndValues_AreIgnored()
    {
        // Arrange
        var evidence = new Evidence
        {
            Answers =
            [
                new QuizAnswer("colour", AnswerValues.Yes),
                new QuizAnswer("main", "seitan"),
                new QuizAnswer("main", AnswerValues.Yes),
                new QuizAnswer("warm", "soup"),
            ],
            Feedback = [new SwipeFeedback(new Dictionary<string, string> { ["main"] = "seitan", ["colour"] = "red" }, true)],
        };

        // Act
        var belief = _calculator.Calculate(evidence);

        // Assert
        var expected = _calculator.Calculate(new Evidence());
        Assert.Equal(expected.Weights, belief.Weights);
    }

    [Fact]
    public void Calculate_ContradictoryEvidence_ThrowsContradictoryAnswersException()
    {
        // Arrange
        var evidence = new Evidence
        {
            Answers = [new QuizAnswer("main", "lentils")],
            NegativeIngredients = ["lentils"],
        };

        // Act
        var exception = Record.Exception(() => _calculator.Calculate(evidence));

        // Assert
        Assert.IsType<ContradictoryAnswersException>(exception);
    }
}

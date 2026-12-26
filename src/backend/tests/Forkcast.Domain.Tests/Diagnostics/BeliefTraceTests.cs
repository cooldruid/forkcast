using Forkcast.Domain.Diagnostics;
using Forkcast.Domain.Quiz;
using Forkcast.Domain.Tests.Quiz;

namespace Forkcast.Domain.Tests.Diagnostics;

public class BeliefTraceTests
{
    private static BeliefTrace Trace(Evidence evidence)
    {
        var options = new QuizOptions();
        var belief = TestQuiz.CreateTasteCalculator(options).Calculate(evidence);

        return BeliefTrace.From(belief, new QuizStatusCalculator(TestQuiz.Catalog, options).Calculate(evidence, belief));
    }

    [Fact]
    public void From_DimensionWithAnyPrior_AddsAnyAsTheRemainingProbability()
    {
        // Arrange
        var evidence = new Evidence();

        // Act
        var trace = Trace(evidence);

        // Assert
        var time = trace.Marginals.Single(m => m.Dimension == "time");
        Assert.Equal(["any", "quick"], time.Options.Select(o => o.OptionId));
        Assert.Equal(1, time.Options.Sum(o => o.Probability), 9);
    }

    [Fact]
    public void From_AnsweredDimension_ReportsQuestionsAskedAndSettled()
    {
        // Arrange
        var evidence = new Evidence
        {
            Answers = [new QuizAnswer("main:tofu", AnswerValues.Yes), new QuizAnswer("main:lentils", AnswerValues.DontKnow)],
        };

        // Act
        var trace = Trace(evidence);

        // Assert
        var main = trace.Marginals.Single(m => m.Dimension == "main");
        Assert.Equal(2, main.QuestionsAsked);
        Assert.True(main.IsSettled);
        Assert.Equal(1, main.ShortlistMass, 9);
    }
}

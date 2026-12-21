using Forkcast.Domain.Diagnostics;
using Forkcast.Domain.Quiz;
using Forkcast.Domain.Tests.Quiz;

namespace Forkcast.Domain.Tests.Diagnostics;

public class BeliefTraceTests
{
    [Fact]
    public void From_DimensionWithAnyPrior_AddsAnyAsTheRemainingProbability()
    {
        // Arrange
        var options = new QuizOptions { MinTerms = 2 };
        var belief = TestQuiz.CreateCalculator(options).Calculate(new Evidence());

        // Act
        var trace = BeliefTrace.From(belief, TestQuiz.Catalog, 2, 0.5);

        // Assert
        var time = trace.Marginals.Single(m => m.Dimension == "time");
        Assert.Equal(["any", "quick"], time.Options.Select(o => o.OptionId));
        Assert.Equal(1, time.Options.Sum(o => o.Probability), 9);
    }

    [Fact]
    public void From_Belief_ListsTopHypothesesByWeight()
    {
        // Arrange
        var options = new QuizOptions { MinTerms = 2 };
        var evidence = new Evidence { Answers = [new QuizAnswer("warm", AnswerValues.Yes)] };
        var belief = TestQuiz.CreateCalculator(options).Calculate(evidence);

        // Act
        var trace = BeliefTrace.From(belief, TestQuiz.Catalog, 2, 0.5);

        // Assert
        Assert.Equal(belief.Weights.Max(), trace.TopHypotheses[0].Weight, 9);
        Assert.Equal(trace.TopHypotheses.Select(h => h.Weight).OrderDescending(), trace.TopHypotheses.Select(h => h.Weight));
        Assert.Equal(belief.CoveredMass(2), trace.CoveredMass, 9);
    }
}

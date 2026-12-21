using Forkcast.Domain.Diagnostics;
using Forkcast.Domain.Questions;
using Forkcast.Domain.Quiz;

namespace Forkcast.Domain.Tests.Quiz;

public class BeliefTests
{
    private static Belief CreateBelief(params (string[] QueryKeys, double Weight)[] hypotheses) => new(
        [.. hypotheses.Select(h => new Hypothesis(new Dictionary<string, AnswerOption>(), 1) { QueryKeys = h.QueryKeys })],
        [.. hypotheses.Select(h => h.Weight)]);

    [Fact]
    public void CoveredMass_OneQuery_ReturnsMassOfTheBestQuery()
    {
        // Arrange
        var belief = CreateBelief((["a"], 1), (["a"], 1), (["b"], 1), (["c"], 1));

        // Act
        var mass = belief.CoveredMass(1);

        // Assert
        Assert.Equal(0.5, mass, 9);
    }

    [Fact]
    public void CoveredMass_TwoQueries_AddsTheSecondBestQuery()
    {
        // Arrange
        var belief = CreateBelief((["a"], 1), (["a"], 1), (["b"], 1), (["c"], 1));

        // Act
        var mass = belief.CoveredMass(2);

        // Assert
        Assert.Equal(0.75, mass, 9);
    }

    [Fact]
    public void CoveredMass_OverlappingQueries_CountsSharedHypothesesOnce()
    {
        // Arrange
        var belief = CreateBelief((["a", "a|x"], 2), (["a", "a|y"], 1), (["b"], 1));

        // Act
        var mass = belief.CoveredMass(2);

        // Assert
        Assert.Equal(1, mass, 9);
    }

    [Fact]
    public void CoveredMass_MoreQueriesThanHypotheses_ReturnsOne()
    {
        // Arrange
        var belief = CreateBelief((["a"], 1), (["b"], 3));

        // Act
        var mass = belief.CoveredMass(5);

        // Assert
        Assert.Equal(1, mass, 9);
    }

    [Fact]
    public void CoverQueries_OverlappingQueries_ReturnsGreedyPicksWithUncoveredMass()
    {
        // Arrange
        var belief = CreateBelief((["a", "a|x"], 2), (["a", "a|y"], 1), (["b"], 1));

        // Act
        var queries = belief.CoverQueries(2);

        // Assert
        Assert.Equal([new QueryMass("a", 0.75), new QueryMass("b", 0.25)], queries);
    }

    [Fact]
    public void TopQueries_OverlappingQueries_SortsByFullMass()
    {
        // Arrange
        var belief = CreateBelief((["a", "a|x"], 2), (["a", "a|y"], 1), (["b"], 1));

        // Act
        var queries = belief.TopQueries(3);

        // Assert
        Assert.Equal(["a", "a|x", "a|y"], queries.Select(q => q.Query));
        Assert.Equal(0.75, queries[0].Mass, 9);
    }
}

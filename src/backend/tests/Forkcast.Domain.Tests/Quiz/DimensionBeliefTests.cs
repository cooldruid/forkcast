using Forkcast.Domain.Questions;
using Forkcast.Domain.Quiz;

namespace Forkcast.Domain.Tests.Quiz;

public class DimensionBeliefTests
{
    private static readonly Question Dimension = new()
    {
        Id = "format",
        QueryPosition = 1,
        DropOrder = 1,
        Options = [],
    };

    private static DimensionBelief Create(params double[] weights) =>
        new(
            Dimension,
            [.. weights.Select((_, i) => (AnswerOption?)TestQuiz.Option($"o{i}"))],
            weights,
            weights);

    [Fact]
    public void Entropy_UniformWeights_ReturnsLogOfCount()
    {
        // Arrange
        var belief = Create(1, 1, 1, 1);

        // Act
        var entropy = belief.Entropy();

        // Assert
        Assert.Equal(2, entropy, 9);
    }

    [Theory]
    [InlineData(2)]
    [InlineData(4)]
    [InlineData(9)]
    [InlineData(10)]
    public void Certainty_UniformWeights_ReturnsExactlyZero(int count)
    {
        // Arrange
        var belief = Create([.. Enumerable.Repeat(1.0, count)]);

        // Act
        var certainty = belief.Certainty();

        // Assert
        Assert.Equal(0, certainty);
    }

    [Fact]
    public void Certainty_SingleWeightedOption_ReturnsOne()
    {
        // Arrange
        var belief = Create(0, 5, 0);

        // Act
        var certainty = belief.Certainty();

        // Assert
        Assert.Equal(1, certainty, 9);
    }

    [Fact]
    public void Certainty_SingleValue_ReturnsOneWithoutDividingByZero()
    {
        // Arrange
        var belief = Create(3);

        // Act
        var certainty = belief.Certainty();

        // Assert
        Assert.Equal(1, certainty, 9);
    }

    [Fact]
    public void Probability_KnownAndUnknownOption_ReturnsNormalizedWeightOrZero()
    {
        // Arrange
        var belief = Create(1, 3);

        // Act
        var known = belief.Probability("o1");
        var unknown = belief.Probability("missing");

        // Assert
        Assert.Equal(0.75, known, 9);
        Assert.Equal(0, unknown);
    }

    [Fact]
    public void ShortlistMass_CountBelowTotal_SumsLargestWeights()
    {
        // Arrange
        var belief = Create(1, 4, 2, 3);

        // Act
        var mass = belief.ShortlistMass(2);

        // Assert
        Assert.Equal(0.7, mass, 9);
    }

    [Fact]
    public void Shortlist_DistinctWeights_ReturnsLargestFirst()
    {
        // Arrange
        var belief = Create(1, 4, 2, 3);

        // Act
        var shortlist = belief.Shortlist(2, new Random(1));

        // Assert
        Assert.Equal(["o1", "o3"], shortlist.Select(o => o!.Id));
    }

    [Fact]
    public void Shortlist_RejectedOptions_LeavesOutZeroWeightValues()
    {
        // Arrange
        var belief = Create(0, 4, 0, 3);

        // Act
        var shortlist = belief.Shortlist(3, new Random(1));

        // Assert
        Assert.Equal(["o1", "o3"], shortlist.Select(o => o!.Id));
    }

    [Fact]
    public void Shortlist_PreferredOptionWithLowWeight_TakesItFirstAndFillsUpByWeight()
    {
        // Arrange
        var belief = Create(1, 4, 2, 3);

        // Act
        var shortlist = belief.Shortlist(3, new Random(1), new HashSet<string> { "o0" });

        // Assert
        Assert.Equal(["o0", "o1", "o3"], shortlist.Select(o => o!.Id));
    }

    [Fact]
    public void Shortlist_MorePreferredThanCount_KeepsTheHeaviestOfThem()
    {
        // Arrange
        var belief = Create(1, 4, 2, 3);

        // Act
        var shortlist = belief.Shortlist(2, new Random(1), new HashSet<string> { "o0", "o2", "o3" });

        // Assert
        Assert.Equal(["o3", "o2"], shortlist.Select(o => o!.Id));
    }

    [Fact]
    public void Shortlist_PreferredOptionWithZeroWeight_LeavesItOut()
    {
        // Arrange
        var belief = Create(0, 4, 2, 3);

        // Act
        var shortlist = belief.Shortlist(2, new Random(1), new HashSet<string> { "o0" });

        // Assert
        Assert.Equal(["o1", "o3"], shortlist.Select(o => o!.Id));
    }

    [Fact]
    public void Shortlist_TiedWeights_DependsOnSeed()
    {
        // Arrange
        var belief = Create(1, 1, 1, 1, 1, 1);

        // Act
        var picks = Enumerable.Range(0, 30)
            .Select(seed => belief.Shortlist(1, new Random(seed))[0]!.Id)
            .ToHashSet();
        var repeated = belief.Shortlist(3, new Random(7)).Select(o => o!.Id);
        var again = belief.Shortlist(3, new Random(7)).Select(o => o!.Id);

        // Assert
        Assert.True(picks.Count > 1);
        Assert.Equal(repeated, again);
    }

    [Fact]
    public void AnyProbability_AnyValueWithWeight_ReturnsItsShare()
    {
        // Arrange
        var belief = new DimensionBelief(Dimension, [TestQuiz.Option("a"), null], [3, 1], [3, 1]);

        // Act
        var any = belief.AnyProbability;

        // Assert
        Assert.Equal(0.25, any, 9);
    }
}

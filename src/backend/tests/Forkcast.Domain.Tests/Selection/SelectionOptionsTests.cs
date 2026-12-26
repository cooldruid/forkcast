using Forkcast.Domain.Selection;

namespace Forkcast.Domain.Tests.Selection;

public class SelectionOptionsTests
{
    [Fact]
    public void GetErrors_Defaults_ReturnsEmpty()
    {
        // Arrange
        var options = new SelectionOptions();

        // Act
        var errors = options.GetErrors();

        // Assert
        Assert.Empty(errors);
    }

    [Fact]
    public void GetErrors_ZeroMaxCardsPerQuery_ReturnsError()
    {
        // Arrange
        var options = new SelectionOptions { MaxCardsPerQuery = 0 };

        // Act
        var errors = options.GetErrors();

        // Assert
        Assert.Single(errors);
    }

    [Fact]
    public void GetErrors_ZeroMaxCardsPerOption_ReturnsError()
    {
        // Arrange
        var options = new SelectionOptions { MaxCardsPerOption = 0 };

        // Act
        var errors = options.GetErrors();

        // Assert
        Assert.Single(errors);
    }

    [Theory]
    [InlineData(-0.1)]
    [InlineData(1.1)]
    public void GetErrors_VarietyToleranceOutsideRange_ReturnsError(double tolerance)
    {
        // Arrange
        var options = new SelectionOptions { VarietyTolerance = tolerance };

        // Act
        var errors = options.GetErrors();

        // Assert
        Assert.Single(errors);
    }
}

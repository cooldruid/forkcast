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
}

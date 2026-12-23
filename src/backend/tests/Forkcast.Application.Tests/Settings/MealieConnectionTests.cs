using Forkcast.Application.Settings;

namespace Forkcast.Application.Tests.Settings;

public class MealieConnectionTests
{
    private static readonly MealieConnection Connection =
        new() { Url = new Uri("http://mealie.lan:9000/"), Token = "secret-token" };

    [Fact]
    public void ToString_WithToken_LeavesItOut()
    {
        // Arrange
        var connection = Connection;

        // Act
        var text = connection.ToString();

        // Assert
        Assert.Contains("http://mealie.lan:9000/", text);
        Assert.DoesNotContain("secret-token", text);
    }

    [Fact]
    public void ToString_SettingsWithToken_LeavesItOut()
    {
        // Arrange
        var settings = new AppSettings { Mealie = Connection };

        // Act
        var text = settings.ToString();

        // Assert
        Assert.DoesNotContain("secret-token", text);
    }
}

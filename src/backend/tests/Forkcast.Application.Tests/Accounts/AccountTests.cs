using Forkcast.Application.Accounts;

namespace Forkcast.Application.Tests.Accounts;

public class AccountTests
{
    [Fact]
    public void ToString_WithPasswordHash_LeavesItOut()
    {
        // Arrange
        var account = new Account(Guid.NewGuid(), "vera", "secret-hash");

        // Act
        var text = account.ToString();

        // Assert
        Assert.Contains("vera", text);
        Assert.DoesNotContain("secret-hash", text);
    }
}

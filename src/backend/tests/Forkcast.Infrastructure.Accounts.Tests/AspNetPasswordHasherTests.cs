namespace Forkcast.Infrastructure.Accounts.Tests;

public sealed class AspNetPasswordHasherTests
{
    private readonly AspNetPasswordHasher _hasher = new();

    [Fact]
    public void Hash_Password_DoesNotContainThePassword()
    {
        // Arrange
        const string password = "correct horse";

        // Act
        var hash = _hasher.Hash(password);

        // Assert
        Assert.DoesNotContain(password, hash);
    }

    [Theory]
    [InlineData("correct horse", true)]
    [InlineData("Correct horse", false)]
    public void Verify_PasswordAgainstHash_MatchesOnlyTheSamePassword(string password, bool expected)
    {
        // Arrange
        var hash = _hasher.Hash("correct horse");

        // Act
        var verified = _hasher.Verify(hash, password);

        // Assert
        Assert.Equal(expected, verified);
    }
}

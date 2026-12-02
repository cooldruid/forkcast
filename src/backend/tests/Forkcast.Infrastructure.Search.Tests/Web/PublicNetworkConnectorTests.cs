using System.Net;
using Forkcast.Infrastructure.Search.Web;

namespace Forkcast.Infrastructure.Search.Tests.Web;

public class PublicNetworkConnectorTests
{
    [Theory]
    [InlineData("127.0.0.1", false)]
    [InlineData("10.1.2.3", false)]
    [InlineData("172.16.0.1", false)]
    [InlineData("172.31.255.255", false)]
    [InlineData("192.168.1.1", false)]
    [InlineData("169.254.169.254", false)]
    [InlineData("100.64.0.1", false)]
    [InlineData("0.0.0.0", false)]
    [InlineData("224.0.0.1", false)]
    [InlineData("255.255.255.255", false)]
    [InlineData("::", false)]
    [InlineData("::1", false)]
    [InlineData("::ffff:192.168.1.1", false)]
    [InlineData("fd00::1", false)]
    [InlineData("fe80::1", false)]
    [InlineData("ff02::1", false)]
    [InlineData("64:ff9b::7f00:1", false)]
    [InlineData("1.1.1.1", true)]
    [InlineData("172.32.0.1", true)]
    [InlineData("93.184.215.14", true)]
    [InlineData("::ffff:1.1.1.1", true)]
    [InlineData("2606:4700::1111", true)]
    public void IsPublic_Address_ReturnsWhetherItIsPublic(string address, bool expected)
    {
        // Arrange
        var ip = IPAddress.Parse(address);

        // Act
        var isPublic = PublicNetworkConnector.IsPublic(ip);

        // Assert
        Assert.Equal(expected, isPublic);
    }
}

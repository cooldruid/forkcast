using System.Net;
using System.Text;
using Forkcast.Application.Mealie;
using Forkcast.Application.Settings;

namespace Forkcast.Infrastructure.Mealie.Tests;

public class MealieClientTests
{
    private const string Token = "secret-token";

    private static MealieConnection Connection(string url = "http://mealie.lan:9000/") =>
        new() { Url = new Uri(url), Token = Token };

    private static MealieClient CreateClient(Func<HttpRequestMessage, HttpResponseMessage> respond) =>
        new(new StubHttpClientFactory(new StubHttpMessageHandler(respond)));

    private static HttpResponseMessage Json(string body) =>
        new(HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    [Fact]
    public async Task TestAsync_ValidToken_ReturnsUserName()
    {
        // Arrange
        var handler = new StubHttpMessageHandler(_ => Json("""{ "username": "anna", "admin": false }"""));
        var client = new MealieClient(new StubHttpClientFactory(handler));

        // Act
        var userName = await client.TestAsync(Connection(), CancellationToken.None);

        // Assert
        Assert.Equal("anna", userName);
        Assert.Equal("http://mealie.lan:9000/api/users/self", handler.Request!.RequestUri!.AbsoluteUri);
        Assert.Equal($"Bearer {Token}", handler.Request.Headers.Authorization!.ToString());
    }

    [Fact]
    public async Task TestAsync_UrlWithSubPath_KeepsIt()
    {
        // Arrange
        var handler = new StubHttpMessageHandler(_ => Json("""{ "username": "anna" }"""));
        var client = new MealieClient(new StubHttpClientFactory(handler));

        // Act
        await client.TestAsync(Connection("http://home.lan/mealie/"), CancellationToken.None);

        // Assert
        Assert.Equal("http://home.lan/mealie/api/users/self", handler.Request!.RequestUri!.AbsoluteUri);
    }

    [Theory]
    [InlineData(false, "Mealie")]
    [InlineData(true, "MealieUntrustedCertificates")]
    public async Task TestAsync_UntrustedCertificatesFlag_UsesMatchingHttpClient(bool allowUntrusted, string name)
    {
        // Arrange
        var factory = new StubHttpClientFactory(new StubHttpMessageHandler(_ => Json("""{ "username": "anna" }""")));
        var client = new MealieClient(factory);

        // Act
        await client.TestAsync(
            Connection() with { AllowUntrustedCertificates = allowUntrusted }, CancellationToken.None);

        // Assert
        Assert.Equal([name], factory.Names);
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized, MealieFailure.TokenRejected)]
    [InlineData(HttpStatusCode.Forbidden, MealieFailure.TokenRejected)]
    [InlineData(HttpStatusCode.MovedPermanently, MealieFailure.Redirected)]
    [InlineData(HttpStatusCode.Found, MealieFailure.Redirected)]
    [InlineData(HttpStatusCode.TemporaryRedirect, MealieFailure.Redirected)]
    [InlineData(HttpStatusCode.PermanentRedirect, MealieFailure.Redirected)]
    [InlineData(HttpStatusCode.NoContent, MealieFailure.NotMealie)]
    [InlineData(HttpStatusCode.NotFound, MealieFailure.NotMealie)]
    [InlineData(HttpStatusCode.InternalServerError, MealieFailure.NotMealie)]
    public async Task TestAsync_UnsuccessfulStatus_ThrowsMatchingFailure(HttpStatusCode status, MealieFailure failure)
    {
        // Arrange
        var client = CreateClient(_ => new HttpResponseMessage(status));

        // Act
        var exception = await Record.ExceptionAsync(() => client.TestAsync(Connection(), CancellationToken.None));

        // Assert
        Assert.Equal(failure, Assert.IsType<MealieConnectionException>(exception).Failure);
    }

    [Theory]
    [InlineData("<html>private-body</html>")]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("[]")]
    [InlineData("{}")]
    [InlineData("""{ "username": null }""")]
    [InlineData("""{ "username": " " }""")]
    [InlineData("""{ "username": { "private-body": 1 } }""")]
    public async Task TestAsync_NotAMealieUser_ThrowsNotMealieWithoutTheBody(string body)
    {
        // Arrange
        var client = CreateClient(_ => Json(body));

        // Act
        var exception = await Record.ExceptionAsync(() => client.TestAsync(Connection(), CancellationToken.None));

        // Assert
        Assert.Equal(MealieFailure.NotMealie, Assert.IsType<MealieConnectionException>(exception).Failure);
        Assert.DoesNotContain("private-body", exception.ToString());
    }

    [Theory]
    [InlineData(HttpRequestError.NameResolutionError, MealieFailure.Unreachable)]
    [InlineData(HttpRequestError.ConnectionError, MealieFailure.Unreachable)]
    [InlineData(HttpRequestError.SecureConnectionError, MealieFailure.SecureConnectionFailed)]
    [InlineData(HttpRequestError.InvalidResponse, MealieFailure.NotMealie)]
    [InlineData(HttpRequestError.ResponseEnded, MealieFailure.NotMealie)]
    public async Task TestAsync_RequestError_ThrowsMatchingFailure(HttpRequestError error, MealieFailure failure)
    {
        // Arrange
        var client = CreateClient(_ => throw new HttpRequestException(error, "failed"));

        // Act
        var exception = await Record.ExceptionAsync(() => client.TestAsync(Connection(), CancellationToken.None));

        // Assert
        Assert.Equal(failure, Assert.IsType<MealieConnectionException>(exception).Failure);
    }

    [Fact]
    public async Task TestAsync_Timeout_ThrowsUnreachable()
    {
        // Arrange
        var client = CreateClient(_ => throw new TaskCanceledException("timeout"));

        // Act
        var exception = await Record.ExceptionAsync(() => client.TestAsync(Connection(), CancellationToken.None));

        // Assert
        Assert.Equal(MealieFailure.Unreachable, Assert.IsType<MealieConnectionException>(exception).Failure);
    }

    [Fact]
    public async Task TestAsync_CallerCancels_ThrowsOperationCanceled()
    {
        // Arrange
        var client = CreateClient(_ => Json("{}"));
        var cancelled = new CancellationToken(canceled: true);

        // Act
        var exception = await Record.ExceptionAsync(() => client.TestAsync(Connection(), cancelled));

        // Assert
        Assert.IsAssignableFrom<OperationCanceledException>(exception);
    }
}

using System.Net;
using System.Text;
using Forkcast.Domain;
using Forkcast.Infrastructure.Search.Web;

namespace Forkcast.Infrastructure.Search.Tests.Web;

public class SearXngSearchProviderTests
{
    private static SearXngSearchProvider CreateProvider(Func<HttpRequestMessage, HttpResponseMessage> respond) =>
        CreateProvider(new StubHttpMessageHandler(respond));

    private static SearXngSearchProvider CreateProvider(StubHttpMessageHandler handler) =>
        new(new HttpClient(handler) { BaseAddress = new Uri("http://searxng/") });

    private static HttpResponseMessage Json(string body) =>
        new(HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    [Fact]
    public async Task SearchAsync_ResultsWithUnusableUrls_ReturnsDistinctHttpUrlsInOrder()
    {
        // Arrange
        var provider = CreateProvider(_ => Json("""
            {
              "results": [
                { "url": "https://b.com/2", "title": "ignored" },
                { "url": "http://a.com/1" },
                { "url": "https://b.com/2" },
                { "url": "ftp://c.com/3" },
                { "url": "not a url" },
                { "url": null },
                { "title": "no url" },
                null
              ]
            }
            """));

        // Act
        var result = await provider.SearchAsync("stew", CancellationToken.None);

        // Assert
        Assert.Equal(["https://b.com/2", "http://a.com/1"], result.Urls.Select(u => u.OriginalString));
    }

    [Fact]
    public async Task SearchAsync_QueryWithSpecialCharacters_EscapesItAndRequestsJson()
    {
        // Arrange
        var handler = new StubHttpMessageHandler(_ => Json("""{ "results": [] }"""));
        var provider = CreateProvider(handler);

        // Act
        await provider.SearchAsync("mac & cheese", CancellationToken.None);

        // Assert
        Assert.Equal("http://searxng/search?q=mac%20%26%20cheese&format=json", handler.RequestedUrl?.AbsoluteUri);
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("null")]
    [InlineData("""{ "results": null }""")]
    [InlineData("<html>")]
    [InlineData("")]
    public async Task SearchAsync_InvalidBody_Throws(string body)
    {
        // Arrange
        var provider = CreateProvider(_ => Json(body));

        // Act
        var exception = await Record.ExceptionAsync(() => provider.SearchAsync("stew", CancellationToken.None));

        // Assert
        Assert.IsType<RecipeSearchException>(exception);
    }

    [Theory]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.TooManyRequests)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task SearchAsync_ErrorStatus_Throws(HttpStatusCode status)
    {
        // Arrange
        var provider = CreateProvider(_ => new HttpResponseMessage(status));

        // Act
        var exception = await Record.ExceptionAsync(() => provider.SearchAsync("stew", CancellationToken.None));

        // Assert
        Assert.IsType<RecipeSearchException>(exception);
    }

    [Fact]
    public async Task SearchAsync_ConnectionFailure_Throws()
    {
        // Arrange
        var provider = CreateProvider(_ => throw new HttpRequestException("refused"));

        // Act
        var exception = await Record.ExceptionAsync(() => provider.SearchAsync("stew", CancellationToken.None));

        // Assert
        Assert.IsType<RecipeSearchException>(exception);
    }

    [Fact]
    public async Task SearchAsync_Timeout_Throws()
    {
        // Arrange
        var provider = CreateProvider(_ => throw new TaskCanceledException("timeout"));

        // Act
        var exception = await Record.ExceptionAsync(() => provider.SearchAsync("stew", CancellationToken.None));

        // Assert
        Assert.IsType<RecipeSearchException>(exception);
    }

    [Fact]
    public async Task SearchAsync_CallerCancels_Throws()
    {
        // Arrange
        var provider = CreateProvider(_ => Json("{}"));
        var cancelled = new CancellationToken(canceled: true);

        // Act
        var exception = await Record.ExceptionAsync(() => provider.SearchAsync("stew", cancelled));

        // Assert
        Assert.IsAssignableFrom<OperationCanceledException>(exception);
    }

    [Fact]
    public async Task SearchAsync_EmptyResults_ReturnsNoUrls()
    {
        // Arrange
        var provider = CreateProvider(_ => Json("""{ "results": [] }"""));

        // Act
        var result = await provider.SearchAsync("stew", CancellationToken.None);

        // Assert
        Assert.Empty(result.Urls);
        Assert.Empty(result.UnresponsiveEngines);
    }

    [Fact]
    public async Task SearchAsync_UnresponsiveEngines_ReportsThem()
    {
        // Arrange
        var provider = CreateProvider(_ => Json(
            """{ "results": [], "unresponsive_engines": [["duckduckgo", "CAPTCHA"]] }"""));

        // Act
        var result = await provider.SearchAsync("stew", CancellationToken.None);

        // Assert
        Assert.Contains("CAPTCHA", Assert.Single(result.UnresponsiveEngines));
    }
}

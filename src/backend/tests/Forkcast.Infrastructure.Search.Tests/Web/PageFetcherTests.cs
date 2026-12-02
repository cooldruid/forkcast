using System.Net;
using System.Text;
using Forkcast.Infrastructure.Search.Web;
using Microsoft.Extensions.Logging.Abstractions;

namespace Forkcast.Infrastructure.Search.Tests.Web;

public class PageFetcherTests
{
    private const int MaxBytes = 1000;

    private static readonly Uri Url = new("https://example.com/dish");

    private static PageFetcher CreateFetcher(Func<HttpRequestMessage, HttpResponseMessage> respond) =>
        new(
            new HttpClient(new StubHttpMessageHandler(respond)) { MaxResponseContentBufferSize = MaxBytes },
            NullLogger<PageFetcher>.Instance);

    private static HttpResponseMessage Html(string body, string mediaType = "text/html") =>
        new(HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8, mediaType) };

    [Fact]
    public async Task FetchAsync_HtmlPage_ReturnsHtmlAndUrl()
    {
        // Arrange
        var fetcher = CreateFetcher(_ => Html("<p>hi</p>"));

        // Act
        var page = await fetcher.FetchAsync(Url, CancellationToken.None);

        // Assert
        Assert.Equal(new FetchedPage(Url, "<p>hi</p>"), page);
    }

    [Fact]
    public async Task FetchAsync_RedirectedPage_ReturnsFinalUrl()
    {
        // Arrange
        var finalUrl = new Uri("https://example.com/final");
        var response = Html("x");
        response.RequestMessage = new HttpRequestMessage(HttpMethod.Get, finalUrl);
        var fetcher = CreateFetcher(_ => response);

        // Act
        var page = await fetcher.FetchAsync(Url, CancellationToken.None);

        // Assert
        Assert.Equal(finalUrl, page?.Url);
    }

    [Theory]
    [InlineData("application/pdf")]
    [InlineData("image/png")]
    [InlineData("application/json")]
    public async Task FetchAsync_NonHtmlContent_ReturnsNull(string mediaType)
    {
        // Arrange
        var fetcher = CreateFetcher(_ => Html("x", mediaType));

        // Act
        var page = await fetcher.FetchAsync(Url, CancellationToken.None);

        // Assert
        Assert.Null(page);
    }

    [Theory]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.BadGateway)]
    public async Task FetchAsync_ErrorStatus_ReturnsNull(HttpStatusCode status)
    {
        // Arrange
        var fetcher = CreateFetcher(_ => new HttpResponseMessage(status) { Content = new StringContent("x", null, "text/html") });

        // Act
        var page = await fetcher.FetchAsync(Url, CancellationToken.None);

        // Assert
        Assert.Null(page);
    }

    [Fact]
    public async Task FetchAsync_PageOverSizeLimit_ReturnsNull()
    {
        // Arrange
        var fetcher = CreateFetcher(_ => Html(new string('x', MaxBytes + 1)));

        // Act
        var page = await fetcher.FetchAsync(Url, CancellationToken.None);

        // Assert
        Assert.Null(page);
    }

    [Fact]
    public async Task FetchAsync_UnknownCharset_ReturnsNull()
    {
        // Arrange
        var response = Html("x");
        response.Content.Headers.ContentType!.CharSet = "made-up";
        var fetcher = CreateFetcher(_ => response);

        // Act
        var page = await fetcher.FetchAsync(Url, CancellationToken.None);

        // Assert
        Assert.Null(page);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task FetchAsync_ConnectionFailureOrTimeout_ReturnsNull(bool timeout)
    {
        // Arrange
        var fetcher = CreateFetcher(_ => throw (timeout ? new TaskCanceledException() : new HttpRequestException()));

        // Act
        var page = await fetcher.FetchAsync(Url, CancellationToken.None);

        // Assert
        Assert.Null(page);
    }

    [Fact]
    public async Task FetchAsync_CallerCancels_Throws()
    {
        // Arrange
        var fetcher = CreateFetcher(_ => Html("x"));
        var cancelled = new CancellationToken(canceled: true);

        // Act
        var exception = await Record.ExceptionAsync(() => fetcher.FetchAsync(Url, cancelled));

        // Assert
        Assert.IsAssignableFrom<OperationCanceledException>(exception);
    }
}

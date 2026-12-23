using System.Net;
using System.Text;
using System.Text.Json;
using Forkcast.Application.Mealie;
using Forkcast.Application.Settings;

namespace Forkcast.Infrastructure.Mealie.Tests;

public class MealieClientRecipeTests
{
    private const string Token = "secret-token";

    private static readonly Uri RecipeUrl = new("https://example.com/lentil-stew");

    private static MealieConnection Connection(string url = "http://mealie.lan:9000/") =>
        new() { Url = new Uri(url), Token = Token };

    private static MealieClient CreateClient(Func<HttpRequestMessage, HttpResponseMessage> respond) =>
        new(new StubHttpClientFactory(new StubHttpMessageHandler(respond)));

    private static HttpResponseMessage Json(string body, HttpStatusCode status = HttpStatusCode.OK) =>
        new(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    private static HttpResponseMessage Found(int total) => Json($$"""{ "page": 1, "total": {{total}}, "items": [] }""");

    private static HttpResponseMessage Imported() => Json("\"lentil-stew\"", HttpStatusCode.Created);

    private static Task CallAsync(
        MealieClient client, string call, MealieConnection connection, CancellationToken cancellationToken) =>
        call switch
        {
            "has" => client.HasRecipeAsync(connection, RecipeUrl, cancellationToken),
            "import" => client.ImportRecipeAsync(connection, RecipeUrl, cancellationToken),
            "tag" => client.TagRecipeAsync(connection, "lentil-stew", "forkcast", cancellationToken),
            _ => throw new ArgumentOutOfRangeException(nameof(call)),
        };

    private static HttpResponseMessage Success(string call) =>
        call switch
        {
            "has" => Found(0),
            "import" => Imported(),
            _ => Json("{}"),
        };

    [Theory]
    [InlineData("http://mealie.lan:9000/", "http://mealie.lan:9000/api/recipes")]
    [InlineData("http://home.lan/mealie/", "http://home.lan/mealie/api/recipes")]
    public async Task HasRecipeAsync_Address_GetsRecipesFilteredByItWithToken(string mealie, string endpoint)
    {
        // Arrange
        var handler = new StubHttpMessageHandler(_ => Found(0));
        var client = new MealieClient(new StubHttpClientFactory(handler));

        // Act
        await client.HasRecipeAsync(Connection(mealie), RecipeUrl, CancellationToken.None);

        // Assert
        Assert.Equal(HttpMethod.Get, handler.Request!.Method);
        Assert.Equal(
            $"{endpoint}?perPage=1&queryFilter=orgURL%20%3D%20%22https%3A%2F%2Fexample.com%2Flentil-stew%22",
            handler.Request.RequestUri!.AbsoluteUri);
        Assert.Equal($"Bearer {Token}", handler.Request.Headers.Authorization!.ToString());
    }

    [Fact]
    public async Task HasRecipeAsync_AddressWithQuoteAmpersandAndNonAscii_KeepsItInsideTheFilter()
    {
        // Arrange
        var handler = new StubHttpMessageHandler(_ => Found(0));
        var client = new MealieClient(new StubHttpClientFactory(handler));
        var address = new Uri("https://example.com/crème\"brûlée?a=\"1&b=2");

        // Act
        await client.HasRecipeAsync(Connection(), address, CancellationToken.None);

        // Assert
        var parameters = handler.Request!.RequestUri!.Query.TrimStart('?').Split('&');
        Assert.Equal(2, parameters.Length);
        Assert.Equal(
            "orgURL = \"https://example.com/cr%C3%A8me%22br%C3%BBl%C3%A9e?a=%221&b=2\"",
            Uri.UnescapeDataString(parameters[1]["queryFilter=".Length..]));
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, true)]
    [InlineData(3, true)]
    public async Task HasRecipeAsync_Total_ReturnsWhetherAboveZero(int total, bool expected)
    {
        // Arrange
        var client = CreateClient(_ => Found(total));

        // Act
        var found = await client.HasRecipeAsync(Connection(), RecipeUrl, CancellationToken.None);

        // Assert
        Assert.Equal(expected, found);
    }

    [Theory]
    [InlineData("http://mealie.lan:9000/", "http://mealie.lan:9000/api/recipes/create/url")]
    [InlineData("http://home.lan/mealie/", "http://home.lan/mealie/api/recipes/create/url")]
    public async Task ImportRecipeAsync_Address_PostsItWithoutTagsOrCategories(string mealie, string endpoint)
    {
        // Arrange
        var handler = new StubHttpMessageHandler(_ => Imported());
        var client = new MealieClient(new StubHttpClientFactory(handler));

        // Act
        var slug = await client.ImportRecipeAsync(Connection(mealie), RecipeUrl, CancellationToken.None);

        // Assert
        Assert.Equal("lentil-stew", slug);
        Assert.Equal(HttpMethod.Post, handler.Request!.Method);
        Assert.Equal(endpoint, handler.Request.RequestUri!.AbsoluteUri);
        Assert.Equal($"Bearer {Token}", handler.Request.Headers.Authorization!.ToString());
        using var body = JsonDocument.Parse(handler.Body!);
        Assert.Equal(RecipeUrl.AbsoluteUri, body.RootElement.GetProperty("url").GetString());
        Assert.False(body.RootElement.GetProperty("includeTags").GetBoolean());
        Assert.False(body.RootElement.GetProperty("includeCategories").GetBoolean());
    }

    [Fact]
    public async Task ImportRecipeAsync_AddressWithQuoteAndNonAscii_PostsItEncoded()
    {
        // Arrange
        var handler = new StubHttpMessageHandler(_ => Imported());
        var client = new MealieClient(new StubHttpClientFactory(handler));
        var address = new Uri("https://example.com/crème?a=\"1&b=2");

        // Act
        await client.ImportRecipeAsync(Connection(), address, CancellationToken.None);

        // Assert
        using var body = JsonDocument.Parse(handler.Body!);
        Assert.Equal(
            "https://example.com/cr%C3%A8me?a=%221&b=2", body.RootElement.GetProperty("url").GetString());
    }

    [Theory]
    [InlineData("http://mealie.lan:9000/", "http://mealie.lan:9000/api/recipes/bulk-actions/tag")]
    [InlineData("http://home.lan/mealie/", "http://home.lan/mealie/api/recipes/bulk-actions/tag")]
    public async Task TagRecipeAsync_SlugAndTag_PostsThemWithToken(string mealie, string endpoint)
    {
        // Arrange
        var handler = new StubHttpMessageHandler(_ => Json("{}"));
        var client = new MealieClient(new StubHttpClientFactory(handler));

        // Act
        await client.TagRecipeAsync(Connection(mealie), "lentil-stew", "forkcast", CancellationToken.None);

        // Assert
        Assert.Equal(HttpMethod.Post, handler.Request!.Method);
        Assert.Equal(endpoint, handler.Request.RequestUri!.AbsoluteUri);
        Assert.Equal($"Bearer {Token}", handler.Request.Headers.Authorization!.ToString());
        Assert.Equal("""{"recipes":["lentil-stew"],"tags":[{"name":"forkcast"}]}""", handler.Body);
    }

    [Theory]
    [InlineData(HttpStatusCode.OK)]
    [InlineData(HttpStatusCode.Created)]
    [InlineData(HttpStatusCode.NoContent)]
    public async Task TagRecipeAsync_AnySuccessStatus_Succeeds(HttpStatusCode status)
    {
        // Arrange
        var client = CreateClient(_ => new HttpResponseMessage(status));

        // Act
        var exception = await Record.ExceptionAsync(
            () => CallAsync(client, "tag", Connection(), CancellationToken.None));

        // Assert
        Assert.Null(exception);
    }

    [Theory]
    [InlineData("has", false, "Mealie")]
    [InlineData("has", true, "MealieUntrustedCertificates")]
    [InlineData("import", false, "Mealie")]
    [InlineData("import", true, "MealieUntrustedCertificates")]
    [InlineData("tag", false, "Mealie")]
    [InlineData("tag", true, "MealieUntrustedCertificates")]
    public async Task CallAsync_UntrustedCertificatesFlag_UsesMatchingHttpClient(
        string call, bool allowUntrusted, string name)
    {
        // Arrange
        var factory = new StubHttpClientFactory(new StubHttpMessageHandler(_ => Success(call)));
        var client = new MealieClient(factory);

        // Act
        await CallAsync(
            client, call, Connection() with { AllowUntrustedCertificates = allowUntrusted }, CancellationToken.None);

        // Assert
        Assert.Equal([name], factory.Names);
    }

    [Theory]
    [InlineData("has", 100)]
    [InlineData("import", 60)]
    [InlineData("tag", 100)]
    public async Task CallAsync_EachCall_OnlyImportChangesTheTimeout(string call, int seconds)
    {
        // Arrange
        var factory = new StubHttpClientFactory(new StubHttpMessageHandler(_ => Success(call)));
        var client = new MealieClient(factory);

        // Act
        await CallAsync(client, call, Connection(), CancellationToken.None);

        // Assert
        Assert.Equal(TimeSpan.FromSeconds(seconds), Assert.Single(factory.Clients).Timeout);
    }

    [Theory]
    [InlineData("has", HttpStatusCode.Unauthorized, MealieFailure.TokenRejected)]
    [InlineData("has", HttpStatusCode.Forbidden, MealieFailure.TokenRejected)]
    [InlineData("has", HttpStatusCode.Found, MealieFailure.Redirected)]
    [InlineData("has", HttpStatusCode.NoContent, MealieFailure.NotMealie)]
    [InlineData("has", HttpStatusCode.BadRequest, MealieFailure.NotMealie)]
    [InlineData("has", HttpStatusCode.NotFound, MealieFailure.NotMealie)]
    [InlineData("has", HttpStatusCode.RequestTimeout, MealieFailure.NotMealie)]
    [InlineData("has", HttpStatusCode.UnprocessableEntity, MealieFailure.NotMealie)]
    [InlineData("has", HttpStatusCode.InternalServerError, MealieFailure.NotMealie)]
    [InlineData("import", HttpStatusCode.BadRequest, MealieFailure.ImportFailed)]
    [InlineData("import", HttpStatusCode.RequestTimeout, MealieFailure.ImportFailed)]
    [InlineData("import", HttpStatusCode.UnprocessableEntity, MealieFailure.ImportFailed)]
    [InlineData("import", HttpStatusCode.InternalServerError, MealieFailure.ImportFailed)]
    [InlineData("import", HttpStatusCode.BadGateway, MealieFailure.ImportFailed)]
    [InlineData("import", HttpStatusCode.GatewayTimeout, MealieFailure.ImportFailed)]
    [InlineData("import", HttpStatusCode.Unauthorized, MealieFailure.TokenRejected)]
    [InlineData("import", HttpStatusCode.Forbidden, MealieFailure.TokenRejected)]
    [InlineData("import", HttpStatusCode.PermanentRedirect, MealieFailure.Redirected)]
    [InlineData("import", HttpStatusCode.OK, MealieFailure.NotMealie)]
    [InlineData("import", HttpStatusCode.NotFound, MealieFailure.NotMealie)]
    [InlineData("tag", HttpStatusCode.Found, MealieFailure.TaggingFailed)]
    [InlineData("tag", HttpStatusCode.Unauthorized, MealieFailure.TaggingFailed)]
    [InlineData("tag", HttpStatusCode.Forbidden, MealieFailure.TaggingFailed)]
    [InlineData("tag", HttpStatusCode.NotFound, MealieFailure.TaggingFailed)]
    [InlineData("tag", HttpStatusCode.UnprocessableEntity, MealieFailure.TaggingFailed)]
    [InlineData("tag", HttpStatusCode.InternalServerError, MealieFailure.TaggingFailed)]
    public async Task CallAsync_UnsuccessfulStatus_ThrowsMatchingFailureWithoutTokenOrBody(
        string call, HttpStatusCode status, MealieFailure failure)
    {
        // Arrange
        var client = CreateClient(_ => Json("\"private-body\"", status));

        // Act
        var exception = await Record.ExceptionAsync(
            () => CallAsync(client, call, Connection(), CancellationToken.None));

        // Assert
        Assert.Equal(failure, Assert.IsType<MealieConnectionException>(exception).Failure);
        Assert.DoesNotContain("private-body", exception.ToString());
        Assert.DoesNotContain(Token, exception.ToString());
    }

    [Theory]
    [InlineData("has", "<html>private-body</html>")]
    [InlineData("has", "")]
    [InlineData("has", "null")]
    [InlineData("has", "[]")]
    [InlineData("has", "{}")]
    [InlineData("has", """{ "total": "private-body" }""")]
    [InlineData("import", "<html>private-body</html>")]
    [InlineData("import", "")]
    [InlineData("import", "null")]
    [InlineData("import", "\" \"")]
    [InlineData("import", """{ "slug": "private-body" }""")]
    public async Task CallAsync_AnswerNotFromMealie_ThrowsNotMealieWithoutTheBody(string call, string body)
    {
        // Arrange
        var status = call == "import" ? HttpStatusCode.Created : HttpStatusCode.OK;
        var client = CreateClient(_ => Json(body, status));

        // Act
        var exception = await Record.ExceptionAsync(
            () => CallAsync(client, call, Connection(), CancellationToken.None));

        // Assert
        Assert.Equal(MealieFailure.NotMealie, Assert.IsType<MealieConnectionException>(exception).Failure);
        Assert.DoesNotContain("private-body", exception.ToString());
    }

    [Theory]
    [InlineData("has", HttpRequestError.ConnectionError, MealieFailure.Unreachable)]
    [InlineData("has", HttpRequestError.SecureConnectionError, MealieFailure.SecureConnectionFailed)]
    [InlineData("import", HttpRequestError.ConnectionError, MealieFailure.Unreachable)]
    [InlineData("import", HttpRequestError.SecureConnectionError, MealieFailure.SecureConnectionFailed)]
    [InlineData("import", HttpRequestError.ResponseEnded, MealieFailure.NotMealie)]
    [InlineData("tag", HttpRequestError.ConnectionError, MealieFailure.TaggingFailed)]
    [InlineData("tag", HttpRequestError.SecureConnectionError, MealieFailure.TaggingFailed)]
    [InlineData("tag", HttpRequestError.ResponseEnded, MealieFailure.TaggingFailed)]
    public async Task CallAsync_RequestError_ThrowsMatchingFailure(
        string call, HttpRequestError error, MealieFailure failure)
    {
        // Arrange
        var client = CreateClient(_ => throw new HttpRequestException(error, "failed"));

        // Act
        var exception = await Record.ExceptionAsync(
            () => CallAsync(client, call, Connection(), CancellationToken.None));

        // Assert
        Assert.Equal(failure, Assert.IsType<MealieConnectionException>(exception).Failure);
    }

    [Theory]
    [InlineData("has", MealieFailure.Unreachable)]
    [InlineData("import", MealieFailure.ImportTimedOut)]
    [InlineData("tag", MealieFailure.TaggingFailed)]
    public async Task CallAsync_Timeout_ThrowsMatchingFailureWithTheCause(string call, MealieFailure failure)
    {
        // Arrange
        var timeout = new TaskCanceledException("timeout");
        var client = CreateClient(_ => throw timeout);

        // Act
        var exception = await Record.ExceptionAsync(
            () => CallAsync(client, call, Connection(), CancellationToken.None));

        // Assert
        Assert.Equal(failure, Assert.IsType<MealieConnectionException>(exception).Failure);
        Assert.Same(timeout, exception.GetBaseException());
    }

    [Theory]
    [InlineData("has")]
    [InlineData("import")]
    [InlineData("tag")]
    public async Task CallAsync_CallerCancels_ThrowsOperationCanceled(string call)
    {
        // Arrange
        var client = CreateClient(_ => Success(call));
        var cancelled = new CancellationToken(canceled: true);

        // Act
        var exception = await Record.ExceptionAsync(() => CallAsync(client, call, Connection(), cancelled));

        // Assert
        Assert.IsAssignableFrom<OperationCanceledException>(exception);
    }
}

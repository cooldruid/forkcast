using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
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

    private const string SavedTag =
        """{"id":"0f8fad5b-d9cb-469f-a165-70867728950e","groupId":"7c9e6679-7425-40de-944b-e07fc1f90ae7","name":"forkcast","slug":"forkcast"}""";

    private const string AttachBody = $$"""{"recipes":["lentil-stew"],"tags":[{{SavedTag}}]}""";

    private static HttpResponseMessage Tags(params string[] items) =>
        Json($$"""{ "page": 1, "total": {{items.Length}}, "items": [{{string.Join(',', items)}}] }""");

    private static string TagStep(HttpRequestMessage request) =>
        request.RequestUri!.AbsolutePath.EndsWith("/bulk-actions/tag", StringComparison.Ordinal) ? "attach"
        : request.Method == HttpMethod.Get ? "find"
        : "create";

    private static HttpResponseMessage TagAnswer(HttpRequestMessage request, bool tagExists = true) =>
        TagStep(request) switch
        {
            "find" => tagExists ? Tags(SavedTag) : Tags(),
            "create" => Json(SavedTag, HttpStatusCode.Created),
            _ => Json("{}"),
        };

    private static Task TagAsync(MealieClient client, CancellationToken cancellationToken = default) =>
        client.TagRecipeAsync(Connection(), "lentil-stew", "forkcast", cancellationToken);

    private static Task CallAsync(
        MealieClient client, string call, MealieConnection connection, CancellationToken cancellationToken) =>
        call switch
        {
            "has" => client.HasRecipeAsync(connection, RecipeUrl, cancellationToken),
            "import" => client.ImportRecipeAsync(connection, RecipeUrl, cancellationToken),
            "tag" => client.TagRecipeAsync(connection, "lentil-stew", "forkcast", cancellationToken),
            _ => throw new ArgumentOutOfRangeException(nameof(call)),
        };

    private static HttpResponseMessage Success(string call, HttpRequestMessage request) =>
        call switch
        {
            "has" => Found(0),
            "import" => Imported(),
            _ => TagAnswer(request),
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
    [InlineData("http://mealie.lan:9000/", "http://mealie.lan:9000/api/")]
    [InlineData("http://home.lan/mealie/", "http://home.lan/mealie/api/")]
    public async Task TagRecipeAsync_ExistingTag_FindsItAndAttachesAllItsFields(string mealie, string api)
    {
        // Arrange
        var handler = new StubHttpMessageHandler(request => TagAnswer(request));
        var client = new MealieClient(new StubHttpClientFactory(handler));

        // Act
        await client.TagRecipeAsync(Connection(mealie), "lentil-stew", "forkcast", CancellationToken.None);

        // Assert
        Assert.Equal([HttpMethod.Get, HttpMethod.Post], handler.Requests.Select(request => request.Method));
        Assert.Equal(
            [
                $"{api}organizers/tags?perPage=1&queryFilter=slug%20%3D%20%22forkcast%22",
                $"{api}recipes/bulk-actions/tag",
            ],
            handler.Requests.Select(request => request.RequestUri!.AbsoluteUri));
        Assert.All(
            handler.Requests,
            request => Assert.Equal($"Bearer {Token}", request.Headers.Authorization!.ToString()));
        Assert.Equal([null, AttachBody], handler.Bodies);
    }

    [Theory]
    [InlineData("http://mealie.lan:9000/", "http://mealie.lan:9000/api/")]
    [InlineData("http://home.lan/mealie/", "http://home.lan/mealie/api/")]
    public async Task TagRecipeAsync_MissingTag_CreatesItAndThenAttachesIt(string mealie, string api)
    {
        // Arrange
        var handler = new StubHttpMessageHandler(request => TagAnswer(request, tagExists: false));
        var client = new MealieClient(new StubHttpClientFactory(handler));

        // Act
        await client.TagRecipeAsync(Connection(mealie), "lentil-stew", "forkcast", CancellationToken.None);

        // Assert
        Assert.Equal(
            [HttpMethod.Get, HttpMethod.Post, HttpMethod.Post], handler.Requests.Select(request => request.Method));
        Assert.Equal(
            [
                $"{api}organizers/tags?perPage=1&queryFilter=slug%20%3D%20%22forkcast%22",
                $"{api}organizers/tags",
                $"{api}recipes/bulk-actions/tag",
            ],
            handler.Requests.Select(request => request.RequestUri!.AbsoluteUri));
        Assert.All(
            handler.Requests,
            request => Assert.Equal($"Bearer {Token}", request.Headers.Authorization!.ToString()));
        Assert.Equal([null, """{"name":"forkcast"}""", AttachBody], handler.Bodies);
    }

    [Theory]
    [InlineData(HttpStatusCode.OK)]
    [InlineData(HttpStatusCode.Created)]
    [InlineData(HttpStatusCode.NoContent)]
    public async Task TagRecipeAsync_AnySuccessStatusWhenAttaching_Succeeds(HttpStatusCode status)
    {
        // Arrange
        var client = CreateClient(
            request => TagStep(request) == "attach" ? new HttpResponseMessage(status) : TagAnswer(request));

        // Act
        var exception = await Record.ExceptionAsync(() => TagAsync(client));

        // Assert
        Assert.Null(exception);
    }

    [Theory]
    [InlineData("find", HttpStatusCode.Created, 1)]
    [InlineData("find", HttpStatusCode.NotFound, 1)]
    [InlineData("find", HttpStatusCode.InternalServerError, 1)]
    [InlineData("create", HttpStatusCode.OK, 3)]
    [InlineData("create", HttpStatusCode.Forbidden, 3)]
    [InlineData("create", HttpStatusCode.InternalServerError, 3)]
    [InlineData("attach", HttpStatusCode.Forbidden, 2)]
    [InlineData("attach", HttpStatusCode.InternalServerError, 2)]
    public async Task TagRecipeAsync_UnsuccessfulStatusInOneCall_ThrowsTaggingFailedAndStops(
        string step, HttpStatusCode status, int requests)
    {
        // Arrange
        var handler = new StubHttpMessageHandler(request => TagStep(request) == step
            ? Json(SavedTag, status)
            : TagAnswer(request, tagExists: step != "create"));
        var client = new MealieClient(new StubHttpClientFactory(handler));

        // Act
        var exception = await Record.ExceptionAsync(() => TagAsync(client));

        // Assert
        Assert.Equal(MealieFailure.TaggingFailed, Assert.IsType<MealieConnectionException>(exception).Failure);
        Assert.Equal(requests, handler.Requests.Count);
        Assert.DoesNotContain(Token, exception.ToString());
    }

    [Theory]
    [InlineData("http://mealie.lan:9000/", "http://mealie.lan:9000/api/", HttpStatusCode.BadRequest)]
    [InlineData("http://home.lan/mealie/", "http://home.lan/mealie/api/", HttpStatusCode.Conflict)]
    [InlineData("http://mealie.lan:9000/", "http://mealie.lan:9000/api/", HttpStatusCode.OK)]
    [InlineData("http://mealie.lan:9000/", "http://mealie.lan:9000/api/", HttpStatusCode.InternalServerError)]
    public async Task TagRecipeAsync_RefusedCreateThenTagFound_AttachesTheFoundTag(
        string mealie, string api, HttpStatusCode status)
    {
        // Arrange
        var finds = 0;
        var handler = new StubHttpMessageHandler(request => TagStep(request) switch
        {
            "find" => ++finds == 1 ? Tags() : Tags(SavedTag),
            "create" => Json("\"private-body\"", status),
            _ => Json("{}"),
        });
        var client = new MealieClient(new StubHttpClientFactory(handler));

        // Act
        await client.TagRecipeAsync(Connection(mealie), "lentil-stew", "forkcast", CancellationToken.None);

        // Assert
        var find = $"{api}organizers/tags?perPage=1&queryFilter=slug%20%3D%20%22forkcast%22";
        Assert.Equal(
            [HttpMethod.Get, HttpMethod.Post, HttpMethod.Get, HttpMethod.Post],
            handler.Requests.Select(request => request.Method));
        Assert.Equal(
            [find, $"{api}organizers/tags", find, $"{api}recipes/bulk-actions/tag"],
            handler.Requests.Select(request => request.RequestUri!.AbsoluteUri));
        Assert.All(
            handler.Requests,
            request => Assert.Equal($"Bearer {Token}", request.Headers.Authorization!.ToString()));
        Assert.Equal([null, """{"name":"forkcast"}""", null, AttachBody], handler.Bodies);
    }

    [Fact]
    public async Task TagRecipeAsync_RefusedCreateThenTagStillMissing_ThrowsTaggingFailedWithTheCreateFailure()
    {
        // Arrange
        var handler = new StubHttpMessageHandler(request => TagStep(request) == "create"
            ? Json("\"private-body\"", HttpStatusCode.Conflict)
            : Tags());
        var client = new MealieClient(new StubHttpClientFactory(handler));

        // Act
        var exception = await Record.ExceptionAsync(() => TagAsync(client));

        // Assert
        Assert.Equal(MealieFailure.TaggingFailed, Assert.IsType<MealieConnectionException>(exception).Failure);
        Assert.Contains("409", exception.GetBaseException().Message);
        Assert.Equal(3, handler.Requests.Count);
        Assert.DoesNotContain("private-body", exception.ToString());
    }

    [Theory]
    [InlineData(HttpStatusCode.InternalServerError, "{}")]
    [InlineData(HttpStatusCode.OK, "{}")]
    [InlineData(HttpStatusCode.OK, """{ "items": [{ "name": "forkcast" }] }""")]
    public async Task TagRecipeAsync_RefusedCreateThenUnusableFind_ThrowsTaggingFailedAndAttachesNothing(
        HttpStatusCode status, string body)
    {
        // Arrange
        var finds = 0;
        var handler = new StubHttpMessageHandler(request => TagStep(request) == "create"
            ? Json("{}", HttpStatusCode.Conflict)
            : ++finds == 1 ? Tags() : Json(body, status));
        var client = new MealieClient(new StubHttpClientFactory(handler));

        // Act
        var exception = await Record.ExceptionAsync(() => TagAsync(client));

        // Assert
        Assert.Equal(MealieFailure.TaggingFailed, Assert.IsType<MealieConnectionException>(exception).Failure);
        Assert.Equal(3, handler.Requests.Count);
        Assert.DoesNotContain(handler.Requests, request => TagStep(request) == "attach");
    }

    [Theory]
    [InlineData(HttpRequestError.ConnectionError)]
    [InlineData(HttpRequestError.ResponseEnded)]
    public async Task TagRecipeAsync_RequestErrorWhenCreating_ThrowsTaggingFailedWithoutFindingAgain(
        HttpRequestError error)
    {
        // Arrange
        var handler = new StubHttpMessageHandler(request => TagStep(request) == "create"
            ? throw new HttpRequestException(error, "failed")
            : Tags());
        var client = new MealieClient(new StubHttpClientFactory(handler));

        // Act
        var exception = await Record.ExceptionAsync(() => TagAsync(client));

        // Assert
        Assert.Equal(MealieFailure.TaggingFailed, Assert.IsType<MealieConnectionException>(exception).Failure);
        Assert.Equal(2, handler.Requests.Count);
    }

    [Theory]
    [InlineData("find", 1)]
    [InlineData("create", 2)]
    [InlineData("attach", 2)]
    public async Task TagRecipeAsync_TimeoutInOneCall_ThrowsTaggingFailedWithTheCauseAndStops(
        string step, int requests)
    {
        // Arrange
        var timeout = new TaskCanceledException("timeout");
        var handler = new StubHttpMessageHandler(request => TagStep(request) == step
            ? throw timeout
            : TagAnswer(request, tagExists: step != "create"));
        var client = new MealieClient(new StubHttpClientFactory(handler));

        // Act
        var exception = await Record.ExceptionAsync(() => TagAsync(client));

        // Assert
        Assert.Equal(MealieFailure.TaggingFailed, Assert.IsType<MealieConnectionException>(exception).Failure);
        Assert.Same(timeout, exception.GetBaseException());
        Assert.Equal(requests, handler.Requests.Count);
    }

    [Theory]
    [InlineData("<html>private-body</html>")]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("[]")]
    [InlineData("{}")]
    [InlineData("""{ "items": null }""")]
    [InlineData("""{ "items": [null] }""")]
    [InlineData("""{ "items": [{ "id": "private-body" }] }""")]
    public async Task TagRecipeAsync_UnusableTagList_ThrowsTaggingFailedAndStops(string body)
    {
        // Arrange
        var handler = new StubHttpMessageHandler(_ => Json(body));
        var client = new MealieClient(new StubHttpClientFactory(handler));

        // Act
        var exception = await Record.ExceptionAsync(() => TagAsync(client));

        // Assert
        Assert.Equal(MealieFailure.TaggingFailed, Assert.IsType<MealieConnectionException>(exception).Failure);
        Assert.Single(handler.Requests);
        Assert.DoesNotContain("private-body", exception.ToString());
    }

    [Theory]
    [InlineData("<html>private-body</html>")]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("{}")]
    public async Task TagRecipeAsync_UnusableCreatedTag_ThrowsTaggingFailedAndAttachesNothing(string body)
    {
        // Arrange
        var handler = new StubHttpMessageHandler(
            request => TagStep(request) == "create" ? Json(body, HttpStatusCode.Created) : Tags());
        var client = new MealieClient(new StubHttpClientFactory(handler));

        // Act
        var exception = await Record.ExceptionAsync(() => TagAsync(client));

        // Assert
        Assert.Equal(MealieFailure.TaggingFailed, Assert.IsType<MealieConnectionException>(exception).Failure);
        Assert.Equal(2, handler.Requests.Count);
        Assert.DoesNotContain("private-body", exception.ToString());
    }

    [Theory]
    [InlineData("find", "id")]
    [InlineData("find", "groupId")]
    [InlineData("find", "name")]
    [InlineData("find", "slug")]
    [InlineData("create", "id")]
    [InlineData("create", "groupId")]
    [InlineData("create", "name")]
    [InlineData("create", "slug")]
    public async Task TagRecipeAsync_TagWithoutOneField_ThrowsTaggingFailedAndAttachesNothing(
        string step, string field)
    {
        // Arrange
        var tag = JsonNode.Parse(SavedTag)!.AsObject();
        tag.Remove(field);
        var incomplete = tag.ToJsonString();
        var handler = new StubHttpMessageHandler(request => TagStep(request) == "create"
            ? Json(incomplete, HttpStatusCode.Created)
            : step == "find" ? Tags(incomplete) : Tags());
        var client = new MealieClient(new StubHttpClientFactory(handler));

        // Act
        var exception = await Record.ExceptionAsync(() => TagAsync(client));

        // Assert
        Assert.Equal(MealieFailure.TaggingFailed, Assert.IsType<MealieConnectionException>(exception).Failure);
        Assert.DoesNotContain(handler.Requests, request => TagStep(request) == "attach");
        Assert.Equal(step == "find" ? 1 : 2, handler.Requests.Count);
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
        var factory = new StubHttpClientFactory(new StubHttpMessageHandler(request => Success(call, request)));
        var client = new MealieClient(factory);

        // Act
        await CallAsync(
            client, call, Connection() with { AllowUntrustedCertificates = allowUntrusted }, CancellationToken.None);

        // Assert
        Assert.NotEmpty(factory.Names);
        Assert.All(factory.Names, used => Assert.Equal(name, used));
    }

    [Theory]
    [InlineData("has", 100)]
    [InlineData("import", 60)]
    [InlineData("tag", 100)]
    public async Task CallAsync_EachCall_OnlyImportChangesTheTimeout(string call, int seconds)
    {
        // Arrange
        var factory = new StubHttpClientFactory(new StubHttpMessageHandler(request => Success(call, request)));
        var client = new MealieClient(factory);

        // Act
        await CallAsync(client, call, Connection(), CancellationToken.None);

        // Assert
        Assert.NotEmpty(factory.Clients);
        Assert.All(factory.Clients, used => Assert.Equal(TimeSpan.FromSeconds(seconds), used.Timeout));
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
        var client = CreateClient(request => Success(call, request));
        var cancelled = new CancellationToken(canceled: true);

        // Act
        var exception = await Record.ExceptionAsync(() => CallAsync(client, call, Connection(), cancelled));

        // Assert
        Assert.IsAssignableFrom<OperationCanceledException>(exception);
    }
}

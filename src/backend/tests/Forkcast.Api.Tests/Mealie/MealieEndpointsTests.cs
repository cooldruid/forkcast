using System.Net;
using System.Net.Http.Json;
using Forkcast.Api.Mealie;
using Forkcast.Api.Tests.Settings;
using Forkcast.Application.Mealie;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Forkcast.Api.Tests.Mealie;

public sealed class MealieEndpointsTests : IDisposable
{
    private const string Token = "secret-token";
    private const string Path = "/api/mealie/recipes";
    private const string RecipeUrl = "https://example.com/lentil-stew";

    private readonly ApiFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    private HttpClient CreateClient(IMealieClient mealie) =>
        _factory.CreateLoggedInClient(_factory.WithWebHostBuilder(host =>
            host.ConfigureTestServices(services => services.AddSingleton(mealie))));

    private static async Task ConnectAsync(HttpClient client)
    {
        var mealie = new { url = "http://mealie.lan:9000/", token = Token };
        var response = await client.PutAsJsonAsync("/api/settings", new { baseTerms = Array.Empty<string>(), diet = (string?)null, mealie });
        response.EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task PostMealieRecipe_NewRecipe_ReturnsNotAlreadyInMealie()
    {
        // Arrange
        var mealie = new StubMealieClient();
        using var client = CreateClient(mealie);
        await ConnectAsync(client);

        // Act
        var response = await client.PostAsJsonAsync(Path, new { url = RecipeUrl });

        // Assert
        var body = await response.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("""{"alreadyInMealie":false}""", body);
        Assert.Equal(RecipeUrl, Assert.Single(mealie.ImportedUrls).AbsoluteUri);
        Assert.Equal(("lentil-stew", "forkcast"), Assert.Single(mealie.Tags));
        Assert.All(mealie.Connections, c => Assert.Equal(Token, c.Token));
        Assert.DoesNotContain(Token, body);
    }

    [Fact]
    public async Task PostMealieRecipe_KnownRecipe_ReturnsAlreadyInMealie()
    {
        // Arrange
        var mealie = new StubMealieClient(knownRecipe: true);
        using var client = CreateClient(mealie);
        await ConnectAsync(client);

        // Act
        var response = await client.PostAsJsonAsync(Path, new { url = RecipeUrl });

        // Assert
        var body = await response.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("""{"alreadyInMealie":true}""", body);
        Assert.Empty(mealie.ImportedUrls);
        Assert.Empty(mealie.Tags);
        Assert.DoesNotContain(Token, body);
    }

    [Fact]
    public async Task PostMealieRecipe_NoConnection_ReturnsConflictWithDetail()
    {
        // Arrange
        var mealie = new StubMealieClient();
        using var client = CreateClient(mealie);

        // Act
        var response = await client.PostAsJsonAsync(Path, new { url = RecipeUrl });

        // Assert
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("Connect Mealie in the settings first.", problem!.Detail);
        Assert.Empty(mealie.Connections);
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("""{ "url": null }""")]
    [InlineData("""{ "url": "" }""")]
    [InlineData("""{ "url": "example.com/lentil-stew" }""")]
    [InlineData("""{ "url": "/lentil-stew" }""")]
    [InlineData("""{ "url": "ftp://example.com/lentil-stew" }""")]
    [InlineData("""{ "url": "file:///etc/passwd" }""")]
    [InlineData("""{ "url": "https://anna:password@example.com/lentil-stew" }""")]
    public async Task PostMealieRecipe_InvalidUrl_ReturnsBadRequestAndCallsNothing(string json)
    {
        // Arrange
        var mealie = new StubMealieClient();
        using var client = CreateClient(mealie);
        await ConnectAsync(client);
        using var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");

        // Act
        var response = await client.PostAsync(Path, content);

        // Assert
        var problem = await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>();
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("This recipe's address isn't valid.", problem!.Detail);
        Assert.Empty(mealie.Connections);
        Assert.DoesNotContain(Token, await response.Content.ReadAsStringAsync());
    }

    [Theory]
    [InlineData(AddRecipeRequest.MaxUrlLength, HttpStatusCode.OK)]
    [InlineData(AddRecipeRequest.MaxUrlLength + 1, HttpStatusCode.BadRequest)]
    public async Task PostMealieRecipe_UrlAtTheLengthLimit_AcceptsOnlyUpToIt(int length, HttpStatusCode expected)
    {
        // Arrange
        using var client = CreateClient(new StubMealieClient());
        await ConnectAsync(client);
        var url = "https://example.com/".PadRight(length, 'a');

        // Act
        var response = await client.PostAsJsonAsync(Path, new { url });

        // Assert
        Assert.Equal(expected, response.StatusCode);
    }

    [Theory]
    [InlineData(MealieFailure.ImportFailed, 422, "Mealie couldn't import this recipe from its site.")]
    [InlineData(
        MealieFailure.ImportTimedOut,
        504,
        "Mealie is taking too long. It may still add the recipe, so check there before trying again.")]
    [InlineData(
        MealieFailure.TaggingFailed,
        502,
        "The recipe was added to Mealie, but the \"forkcast\" tag couldn't be.")]
    [InlineData(MealieFailure.Unreachable, 502, "Can't reach Mealie at that address.")]
    [InlineData(
        MealieFailure.SecureConnectionFailed,
        502,
        "Couldn't make a secure connection to that address. Check that it uses https, or allow untrusted certificates if its certificate is self-signed.")]
    [InlineData(MealieFailure.TokenRejected, 422, "Mealie didn't accept the API token.")]
    [InlineData(MealieFailure.Redirected, 422, "That address redirects somewhere else. Use the final address.")]
    [InlineData(MealieFailure.NotMealie, 502, "That address didn't answer like Mealie.")]
    public async Task PostMealieRecipe_ClientFailure_ReturnsStatusWithDetail(
        MealieFailure failure, int status, string detail)
    {
        // Arrange
        using var client = CreateClient(new StubMealieClient(failure));
        await ConnectAsync(client);

        // Act
        var response = await client.PostAsJsonAsync(Path, new { url = RecipeUrl });

        // Assert
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal(status, (int)response.StatusCode);
        Assert.Equal(detail, problem!.Detail);
        Assert.DoesNotContain(Token, await response.Content.ReadAsStringAsync());
    }
}

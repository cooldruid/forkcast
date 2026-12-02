using System.Net;
using System.Net.Http.Json;
using System.Text;
using Forkcast.Api.Batches;
using Forkcast.Domain;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Forkcast.Api.Tests.Batches;

public class BatchEndpointsTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private HttpClient CreateClient(IRecipeSource? source = null) =>
        factory
            .WithWebHostBuilder(host => host.ConfigureTestServices(services =>
                services.AddSingleton(source ?? new StubRecipeSource())))
            .CreateClient();

    [Fact]
    public async Task PostBatch_AnsweredQuestion_ReturnsCards()
    {
        // Arrange
        using var client = CreateClient();
        var request = new BatchRequest { Selections = new() { ["main"] = "lentils" } };

        // Act
        var response = await client.PostAsJsonAsync("/api/batch", request);

        // Assert
        var batch = await response.Content.ReadFromJsonAsync<BatchResponse>();
        Assert.NotNull(batch);
        Assert.Equal(
            [
                new CardResponse("Lentil Stew", "https://www.example.com/lentil-stew", "https://example.com/stew.jpg", 2, "example.com"),
                new CardResponse("Lentil Curry", "https://other.com/curry", null, null, "other.com"),
            ],
            batch.Cards);
        Assert.Empty(batch.RandomPicks);
    }

    [Fact]
    public async Task PostBatch_SeenUrl_LeavesItOut()
    {
        // Arrange
        using var client = CreateClient();
        var request = new BatchRequest
        {
            Selections = new() { ["main"] = "lentils" },
            SeenUrls = ["https://other.com/curry"],
        };

        // Act
        var response = await client.PostAsJsonAsync("/api/batch", request);

        // Assert
        var batch = await response.Content.ReadFromJsonAsync<BatchResponse>();
        Assert.Equal("Lentil Stew", Assert.Single(batch!.Cards).Title);
    }

    [Fact]
    public async Task PostBatch_EmptyObject_ReturnsRandomPicks()
    {
        // Arrange
        using var client = CreateClient();
        var request = new BatchRequest();

        // Act
        var response = await client.PostAsJsonAsync("/api/batch", request);

        // Assert
        var batch = await response.Content.ReadFromJsonAsync<BatchResponse>();
        Assert.Equal(["main", "format"], batch!.RandomPicks.Select(p => p.QuestionId));
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("""{ "seenUrls": ["/relative"] }""")]
    [InlineData("""{ "seenUrls": ["ftp://a.com/1"] }""")]
    [InlineData("""{ "seenUrls": [null] }""")]
    [InlineData("""{ "positiveIngredients": [null] }""")]
    [InlineData("""{ "negativeIngredients": ["xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx"] }""")]
    public async Task PostBatch_InvalidBody_ReturnsBadRequest(string body)
    {
        // Arrange
        using var client = CreateClient();
        using var content = new StringContent(body, Encoding.UTF8, "application/json");

        // Act
        var response = await client.PostAsync("/api/batch", content);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task PostBatch_TooManyItems_ReturnsBadRequestForEachField()
    {
        // Arrange
        using var client = CreateClient();
        var request = new BatchRequest
        {
            Selections = Enumerable.Range(0, BatchRequest.MaxSelections + 1).ToDictionary(i => $"q{i}", string? (_) => "x"),
            PositiveIngredients = [.. Enumerable.Repeat("x", BatchRequest.MaxIngredients + 1)],
            NegativeIngredients = [.. Enumerable.Repeat("x", BatchRequest.MaxIngredients + 1)],
            SeenUrls = [.. Enumerable.Repeat("https://a.com", BatchRequest.MaxSeenUrls + 1)],
        };

        // Act
        var response = await client.PostAsJsonAsync("/api/batch", request);

        // Assert
        var problem = await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>();
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(4, problem!.Errors.Count);
    }

    [Theory]
    [InlineData(true, HttpStatusCode.ServiceUnavailable, "Recipe search is unavailable")]
    [InlineData(false, HttpStatusCode.InternalServerError, "Something went wrong")]
    public async Task PostBatch_SourceFails_ReturnsErrorWithMessageButNoInternals(
        bool isSearchFailure, HttpStatusCode expectedStatus, string expectedDetail)
    {
        // Arrange
        Exception exception = isSearchFailure
            ? new RecipeSearchException("secret internals")
            : new InvalidCastException("secret internals");
        using var client = CreateClient(new FailingRecipeSource(exception));

        // Act
        var response = await client.PostAsJsonAsync("/api/batch", new BatchRequest());

        // Assert
        var body = await response.Content.ReadAsStringAsync();
        Assert.Equal(expectedStatus, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Contains(expectedDetail, body);
        Assert.DoesNotContain("secret internals", body);
    }
}

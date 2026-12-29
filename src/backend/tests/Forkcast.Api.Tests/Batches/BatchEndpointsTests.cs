using System.Net;
using System.Net.Http.Json;
using System.Text;
using Forkcast.Api.Batches;
using Forkcast.Api.Quiz;
using Forkcast.Domain;
using Forkcast.Domain.Diagnostics;
using Forkcast.Domain.Quiz;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Forkcast.Api.Tests.Batches;

public class BatchEndpointsTests(ApiFactory factory)
    : IClassFixture<ApiFactory>
{
    private static readonly QuizAnswerRequest Lentils = new("main:lentils", AnswerValues.Yes);

    private HttpClient CreateClient(IRecipeSource? source = null, bool debugMode = false) =>
        factory
            .WithWebHostBuilder(host => host
                .UseSetting("DebugMode", debugMode.ToString())
                .ConfigureTestServices(services => services.AddSingleton(source ?? new StubRecipeSource())))
            .CreateClient();

    [Fact]
    public async Task PostBatch_AnsweredQuestion_ReturnsCardsWithSelections()
    {
        // Arrange
        using var client = CreateClient();
        var request = new BatchRequest { Answers = [Lentils], Seed = 1 };

        // Act
        var response = await client.PostAsJsonAsync("/api/batch", request);

        // Assert
        var batch = await response.Content.ReadFromJsonAsync<BatchResponse>();
        Assert.NotNull(batch);
        Assert.Equal(
            [
                ("Lentil Stew", "https://www.example.com/lentil-stew", "https://example.com/stew.jpg", 2, "example.com"),
                ("Lentil Curry", "https://other.com/curry", null, null, "other.com"),
            ],
            batch.Cards.Select(c => (c.Title, c.Url, c.ImageUrl, c.TotalMinutes, c.Source)));
        Assert.All(batch.Cards, c => Assert.Equal("lentils", c.Selections["main"]));
    }

    [Fact]
    public async Task PostBatch_PickedTiles_RulesOutTheUnpicked()
    {
        // Arrange
        using var client = factory
            .WithGroupedMains(host => host
                .UseSetting("DebugMode", "true")
                .ConfigureTestServices(services => services.AddSingleton<IRecipeSource>(new StubRecipeSource())))
            .CreateClient();
        var request = new BatchRequest
        {
            Answers =
            [
                new("main/legumes", AnswerValues.Yes),
                new("main/legumes/options", AnswerValues.Yes, ["chickpeas"]),
            ],
        };

        // Act
        var response = await client.PostAsJsonAsync("/api/batch", request);

        // Assert
        var batch = await response.Content.ReadFromJsonAsync<BatchResponse>();
        var mains = batch!.Debug!.Belief.Marginals.Single(m => m.Dimension == "main").Options;
        Assert.Equal(0, mains.Single(o => o.OptionId == "lentils").Probability);
        Assert.True(mains.Single(o => o.OptionId == "chickpeas").Probability > 0);
    }

    [Fact]
    public async Task PostBatch_SeenUrl_LeavesItOut()
    {
        // Arrange
        using var client = CreateClient();
        var request = new BatchRequest
        {
            Answers = [Lentils],
            SeenUrls = ["https://other.com/curry"],
        };

        // Act
        var response = await client.PostAsJsonAsync("/api/batch", request);

        // Assert
        var batch = await response.Content.ReadFromJsonAsync<BatchResponse>();
        Assert.Equal("Lentil Stew", Assert.Single(batch!.Cards).Title);
    }

    [Fact]
    public async Task PostBatch_EmptyObject_ReturnsOk()
    {
        // Arrange
        using var client = CreateClient();
        using var content = new StringContent("{}", Encoding.UTF8, "application/json");

        // Act
        var response = await client.PostAsync("/api/batch", content);

        // Assert
        var batch = await response.Content.ReadFromJsonAsync<BatchResponse>();
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(batch?.Cards);
    }

    [Fact]
    public async Task PostBatch_ContradictoryEvidence_ReturnsUnprocessableEntity()
    {
        // Arrange
        using var client = CreateClient();
        var request = new BatchRequest
        {
            Answers = [new("time:quick", AnswerValues.Yes), new("time:quick", AnswerValues.No)],
        };

        // Act
        var response = await client.PostAsJsonAsync("/api/batch", request);

        // Assert
        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("""{ "seenUrls": ["/relative"] }""")]
    [InlineData("""{ "seenUrls": ["ftp://a.com/1"] }""")]
    [InlineData("""{ "seenUrls": [null] }""")]
    [InlineData("""{ "positiveIngredients": [null] }""")]
    [InlineData("""{ "negativeIngredients": ["xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx"] }""")]
    [InlineData("""{ "feedback": [null] }""")]
    [InlineData("""{ "feedback": [{ "liked": true }] }""")]
    [InlineData("""{ "feedback": [{ "selections": { "main": null }, "liked": true }] }""")]
    [InlineData("""{ "round": -1 }""")]
    [InlineData("""{ "round": 10001 }""")]
    [InlineData("""{ "answers": [{ "questionId": "warm" }] }""")]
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
            Answers = [.. Enumerable.Repeat(Lentils, QuizRequest.MaxAnswers + 1)],
            Feedback = [.. Enumerable.Repeat(new FeedbackRequest(new() { ["main"] = "lentils" }, true), BatchRequest.MaxFeedback + 1)],
            PositiveIngredients = [.. Enumerable.Repeat("x", BatchRequest.MaxIngredients + 1)],
            NegativeIngredients = [.. Enumerable.Repeat("x", BatchRequest.MaxIngredients + 1)],
            SeenUrls = [.. Enumerable.Repeat("https://a.com", BatchRequest.MaxSeenUrls + 1)],
        };

        // Act
        var response = await client.PostAsJsonAsync("/api/batch", request);

        // Assert
        var problem = await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>();
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(5, problem!.Errors.Count);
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

    [Fact]
    public async Task PostBatch_DebugModeOn_IncludesTheTrace()
    {
        // Arrange
        using var client = CreateClient(debugMode: true);
        var request = new BatchRequest { Answers = [Lentils], Seed = 1 };

        // Act
        var response = await client.PostAsJsonAsync("/api/batch", request);

        // Assert
        var batch = await response.Content.ReadFromJsonAsync<BatchResponse>();
        Assert.NotEmpty(batch!.Debug!.Queries);
        Assert.Equal(batch.Cards.Count, batch.Debug.Candidates.Count(c => c.Outcome == CandidateOutcomes.Selected));
    }

    [Fact]
    public async Task PostBatch_DebugModeOff_OmitsDebug()
    {
        // Arrange
        using var client = CreateClient();
        var request = new BatchRequest { Answers = [Lentils], Seed = 1 };

        // Act
        var response = await client.PostAsJsonAsync("/api/batch", request);

        // Assert
        var json = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("\"debug\"", json);
    }
}

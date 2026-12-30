using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Forkcast.Api.Quiz;
using Forkcast.Domain.Quiz;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.TestHost;

namespace Forkcast.Api.Tests.Quiz;

public class QuizEndpointsTests(ApiFactory factory)
    : IClassFixture<ApiFactory>
{
    private HttpClient CreateClient(bool debugMode) =>
        factory.CreateLoggedInClient(
            factory.WithWebHostBuilder(host => host.UseSetting("DebugMode", debugMode.ToString())));

    private HttpClient CreateGroupedClient() =>
        factory.CreateLoggedInClient(factory.WithGroupedMains(host => host.UseSetting("DebugMode", "true")));

    [Fact]
    public async Task PostNext_GroupAnsweredYes_ReturnsItsOptions()
    {
        // Arrange
        using var client = CreateGroupedClient();
        var request = new QuizRequest { Answers = [new QuizAnswerRequest("main/legumes", AnswerValues.Yes)] };

        // Act
        var response = await client.PostAsJsonAsync("/api/quiz/next", request);

        // Assert
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(
            """[{"id":"lentils","label":"Lentils"},{"id":"chickpeas","label":"Chickpeas"}]""",
            json.GetProperty("question").GetProperty("options").GetRawText());
    }

    [Fact]
    public async Task PostNext_NotATileScreen_OmitsOptions()
    {
        // Arrange
        using var client = CreateGroupedClient();

        // Act
        var response = await client.PostAsJsonAsync("/api/quiz/next", new QuizRequest());

        // Assert
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(json.GetProperty("question").TryGetProperty("options", out _));
    }

    [Fact]
    public async Task PostNext_PicksWithAnUnknownId_CountsOnlyTheKnownPicks()
    {
        // Arrange
        using var client = CreateGroupedClient();
        var request = new QuizRequest
        {
            Answers =
            [
                new QuizAnswerRequest("main/legumes", AnswerValues.Yes),
                new QuizAnswerRequest("main/legumes/options", AnswerValues.Yes, ["chickpeas", "unknown"]),
            ],
        };

        // Act
        var response = await client.PostAsJsonAsync("/api/quiz/next", request);

        // Assert
        var step = await response.Content.ReadFromJsonAsync<QuizStepResponse>();
        var mains = step!.Debug!.Belief.Marginals.Single(m => m.Dimension == "main").Options;
        Assert.Equal(0, mains.Single(o => o.OptionId == "lentils").Probability);
        Assert.True(mains.Single(o => o.OptionId == "chickpeas").Probability > 0);
    }

    [Theory]
    [InlineData(QuizRequest.MaxPicks + 1, 1)]
    [InlineData(1, QuizRequest.MaxIdLength + 1)]
    [InlineData(1, 0)]
    public async Task PostNext_PicksOverTheLimits_ReturnsBadRequest(int count, int length)
    {
        // Arrange
        using var client = factory.CreateLoggedInClient();
        var request = new QuizRequest
        {
            Answers = [new QuizAnswerRequest("warm", AnswerValues.Yes, [.. Enumerable.Repeat(new string('x', length), count)])],
        };

        // Act
        var response = await client.PostAsJsonAsync("/api/quiz/next", request);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task PostNext_NoAnswers_ReturnsQuestion()
    {
        // Arrange
        using var client = factory.CreateLoggedInClient();

        // Act
        var response = await client.PostAsJsonAsync("/api/quiz/next", new QuizRequest());

        // Assert
        var step = await response.Content.ReadFromJsonAsync<QuizStepResponse>();
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(step?.Question);
        Assert.InRange(step.Progress, 0, 0.99);
    }

    [Fact]
    public async Task PostNext_MaxQuestionsAnswered_ReturnsNullQuestion()
    {
        // Arrange
        using var client = factory.CreateLoggedInClient(
            factory.WithWebHostBuilder(host => host.UseSetting("Quiz:MaxQuestions", "4")));
        var request = new QuizRequest
        {
            Answers = [.. new[] { "warm", "time:quick", "main:tofu", "cuisine:italian" }.Select(id => new QuizAnswerRequest(id, AnswerValues.DontKnow))],
        };

        // Act
        var response = await client.PostAsJsonAsync("/api/quiz/next", request);

        // Assert
        var step = await response.Content.ReadFromJsonAsync<QuizStepResponse>();
        Assert.Null(step!.Question);
        Assert.Equal(1, step.Progress);
    }

    [Fact]
    public async Task PostNext_TooManyAnswersAndIngredients_ReturnsBadRequestForEachField()
    {
        // Arrange
        using var client = factory.CreateLoggedInClient();
        var request = new QuizRequest
        {
            Answers = [.. Enumerable.Repeat(new QuizAnswerRequest("warm", "yes"), QuizRequest.MaxAnswers + 1)],
            PositiveIngredients = [.. Enumerable.Repeat("x", QuizRequest.MaxIngredients + 1)],
            NegativeIngredients = [.. Enumerable.Repeat("x", QuizRequest.MaxIngredients + 1)],
        };

        // Act
        var response = await client.PostAsJsonAsync("/api/quiz/next", request);

        // Assert
        var problem = await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>();
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(3, problem!.Errors.Count);
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("""{ "answers": [null] }""")]
    [InlineData("""{ "answers": [{ "questionId": "warm" }] }""")]
    [InlineData("""{ "answers": [{ "questionId": "", "value": "yes" }] }""")]
    [InlineData("""{ "positiveIngredients": [null] }""")]
    public async Task PostNext_MalformedBody_ReturnsBadRequest(string body)
    {
        // Arrange
        using var client = factory.CreateLoggedInClient();
        using var content = new StringContent(body, Encoding.UTF8, "application/json");

        // Act
        var response = await client.PostAsync("/api/quiz/next", content);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task PostNext_ContradictoryEvidence_ReturnsUnprocessableEntityWithUserFacingDetail()
    {
        // Arrange
        using var client = factory.CreateLoggedInClient();
        var request = new QuizRequest
        {
            Answers = [new QuizAnswerRequest("time:quick", AnswerValues.Yes), new QuizAnswerRequest("time:quick", AnswerValues.No)],
        };

        // Act
        var response = await client.PostAsJsonAsync("/api/quiz/next", request);

        // Assert
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("Those answers rule out every option. Try going back and changing one.", problem!.Detail);
    }

    [Fact]
    public async Task PostNext_DebugModeOn_IncludesTheTrace()
    {
        // Arrange
        using var client = CreateClient(debugMode: true);

        // Act
        var response = await client.PostAsJsonAsync("/api/quiz/next", new QuizRequest());

        // Assert
        var step = await response.Content.ReadFromJsonAsync<QuizStepResponse>();
        Assert.Equal(step!.Question!.Id, step.Debug!.Questions[0].Id);
        Assert.NotEmpty(step.Debug.Belief.Marginals);
        Assert.True(step.Debug.Questions[0].IsChosen);
    }

    [Fact]
    public async Task PostNext_DebugModeOff_OmitsDebug()
    {
        // Arrange
        using var client = CreateClient(debugMode: false);

        // Act
        var response = await client.PostAsJsonAsync("/api/quiz/next", new QuizRequest());

        // Assert
        var json = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("\"debug\"", json);
    }
}

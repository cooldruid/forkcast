using System.Net.Http.Json;
using Forkcast.Api.Questions;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Forkcast.Api.Tests.Questions;

public class QuestionsEndpointTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public async Task GetQuestions_ShippedConfig_ReturnsQuestionsInFileOrder()
    {
        // Arrange
        using var client = factory.CreateClient();

        // Act
        var questions = await client.GetFromJsonAsync<List<QuestionResponse>>("/api/questions");

        // Assert
        Assert.NotNull(questions);
        Assert.Equal(["format", "cuisine", "main", "time"], questions.Select(q => q.Id));
        Assert.All(questions, q => Assert.NotEmpty(q.Options));
    }

    [Fact]
    public async Task GetQuestions_ShippedConfig_DoesNotExposeQueryInternals()
    {
        // Arrange
        using var client = factory.CreateClient();

        // Act
        var json = await client.GetStringAsync("/api/questions");

        // Assert
        Assert.DoesNotContain("terms", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("dropOrder", json);
        Assert.DoesNotContain("queryPosition", json);
    }
}

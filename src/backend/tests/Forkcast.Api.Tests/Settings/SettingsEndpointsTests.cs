using System.Net;
using System.Net.Http.Json;
using System.Text;
using Forkcast.Api.Batches;
using Forkcast.Api.Quiz;
using Forkcast.Api.Settings;
using Forkcast.Domain;
using Forkcast.Domain.Quiz;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Forkcast.Api.Tests.Settings;

public sealed class SettingsEndpointsTests : IDisposable
{
    private const string Url = "http://mealie.lan:9000/";
    private const string Token = "secret-token";

    private readonly ApiFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    private static object Body(string url = Url, string? token = Token, params string[] baseTerms) =>
        new { baseTerms, diet = (string?)null, mealie = new { url, token } };

    private static object DietBody(string? diet) =>
        new { baseTerms = Array.Empty<string>(), diet, mealie = (object?)null };

    [Fact]
    public async Task GetSettings_NothingSaved_ReturnsDefaults()
    {
        // Arrange
        using var client = _factory.CreateLoggedInClient();

        // Act
        var response = await client.GetAsync("/api/settings");

        // Assert
        Assert.Equal("""{"baseTerms":[],"diet":null,"mealie":null}""", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task PutSettings_ValidSettings_ReturnsThemOnNextGet()
    {
        // Arrange
        using var client = _factory.CreateLoggedInClient();
        var body = Body("http://mealie.lan:9000/sub", Token, " vegan ", "Vegan", "gluten free");

        // Act
        var put = await client.PutAsJsonAsync("/api/settings", body);
        var settings = await client.GetFromJsonAsync<SettingsResponse>("/api/settings");

        // Assert
        Assert.Equal(HttpStatusCode.OK, put.StatusCode);
        Assert.Equal(["vegan", "gluten free"], settings!.BaseTerms);
        Assert.Equal(new MealieResponse("http://mealie.lan:9000/sub/", true, false), settings.Mealie);
    }

    [Fact]
    public async Task PutSettings_UntrustedCertificatesAllowed_ReturnsItOnNextGet()
    {
        // Arrange
        using var client = _factory.CreateLoggedInClient();
        var mealie = new { url = "https://mealie.lan/", token = Token, allowUntrustedCertificates = true };

        // Act
        await client.PutAsJsonAsync("/api/settings", new { baseTerms = Array.Empty<string>(), diet = (string?)null, mealie });
        var response = await client.GetAsync("/api/settings");

        // Assert
        Assert.Equal(
            """{"baseTerms":[],"diet":null,"mealie":{"url":"https://mealie.lan/","hasToken":true,"allowUntrustedCertificates":true}}""",
            await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task PutSettings_TurningUntrustedCertificatesOnWithoutToken_ReturnsBadRequest()
    {
        // Arrange
        using var client = _factory.CreateLoggedInClient();
        await client.PutAsJsonAsync("/api/settings", Body());
        var mealie = new { url = Url, allowUntrustedCertificates = true };

        // Act
        var response = await client.PutAsJsonAsync("/api/settings", new { baseTerms = Array.Empty<string>(), diet = (string?)null, mealie });

        // Assert
        var problem = await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>();
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("Enter the API token again to allow untrusted certificates.", problem!.Detail);
        Assert.Equal("mealie.token", Assert.Single(problem.Errors).Key);
        Assert.False((await client.GetFromJsonAsync<SettingsResponse>("/api/settings"))!.Mealie!.AllowUntrustedCertificates);
    }

    [Fact]
    public async Task PutSettings_NullMealie_RemovesTheConnection()
    {
        // Arrange
        using var client = _factory.CreateLoggedInClient();
        await client.PutAsJsonAsync("/api/settings", Body());

        // Act
        await client.PutAsJsonAsync("/api/settings", new { baseTerms = Array.Empty<string>(), diet = (string?)null, mealie = (object?)null });

        // Assert
        Assert.DoesNotContain(Token, await File.ReadAllTextAsync(_factory.SettingsPath));
        Assert.Null((await client.GetFromJsonAsync<SettingsResponse>("/api/settings"))!.Mealie);
    }

    [Theory]
    [InlineData("""{ "baseTerms": [], "diet": null }""")]
    [InlineData("""{ "diet": null, "mealie": null }""")]
    [InlineData("""{ "baseTerms": [], "mealie": null }""")]
    public async Task PutSettings_PropertyLeftOut_ReturnsBadRequestAndKeepsTheConnection(string body)
    {
        // Arrange
        using var client = _factory.CreateLoggedInClient();
        await client.PutAsJsonAsync("/api/settings", Body());
        using var content = new StringContent(body, Encoding.UTF8, "application/json");

        // Act
        var response = await client.PutAsync("/api/settings", content);

        // Assert
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("The request was not valid.", problem!.Detail);
        Assert.Contains(Token, await File.ReadAllTextAsync(_factory.SettingsPath));
    }

    [Fact]
    public async Task GetSettings_SavedToken_NeverReturnsIt()
    {
        // Arrange
        using var client = _factory.CreateLoggedInClient();
        var put = await client.PutAsJsonAsync("/api/settings", Body());

        // Act
        var get = await client.GetAsync("/api/settings");

        // Assert
        Assert.DoesNotContain(Token, await put.Content.ReadAsStringAsync());
        Assert.DoesNotContain(Token, await get.Content.ReadAsStringAsync());
    }

    [Theory]
    [InlineData("http://other.lan:9000/")]
    [InlineData("https://mealie.lan:9000/")]
    [InlineData("http://mealie.lan:9001/")]
    [InlineData("http://mealie.lan:9000/sub")]
    public async Task PutSettings_NewUrlWithoutToken_ReturnsBadRequest(string url)
    {
        // Arrange
        using var client = _factory.CreateLoggedInClient();
        await client.PutAsJsonAsync("/api/settings", Body());

        // Act
        var response = await client.PutAsJsonAsync("/api/settings", Body(url, null));

        // Assert
        var problem = await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>();
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("Enter the API token for this Mealie address.", problem!.Detail);
        Assert.Equal("mealie.token", Assert.Single(problem.Errors).Key);
        Assert.Equal(Url, (await client.GetFromJsonAsync<SettingsResponse>("/api/settings"))!.Mealie!.Url);
    }

    [Fact]
    public async Task PutSettings_SameUrlWithoutToken_KeepsSavedToken()
    {
        // Arrange
        using var client = _factory.CreateLoggedInClient();
        await client.PutAsJsonAsync("/api/settings", Body());

        // Act
        var response = await client.PutAsJsonAsync("/api/settings", Body("http://mealie.lan:9000", null, "vegan"));

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(Token, await File.ReadAllTextAsync(_factory.SettingsPath));
    }

    [Theory]
    [InlineData("""{ "baseTerms": [" "], "diet": null, "mealie": null }""")]
    [InlineData("""{ "baseTerms": [null], "diet": null, "mealie": null }""")]
    public async Task PutSettings_BlankBaseTerm_ReturnsBadRequest(string body)
    {
        // Arrange
        using var client = _factory.CreateLoggedInClient();
        using var content = new StringContent(body, Encoding.UTF8, "application/json");

        // Act
        var response = await client.PutAsync("/api/settings", content);

        // Assert
        var problem = await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>();
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("Base search terms must not be blank.", problem!.Detail);
        Assert.Equal("baseTerms", Assert.Single(problem.Errors).Key);
    }

    public static TheoryData<string[], string, string, string> InvalidSettings => new()
    {
        { Enumerable.Range(0, 11).Select(i => $"term{i}").ToArray(), Url, Token, "baseTerms" },
        { [new string('a', 51)], Url, Token, "baseTerms" },
        { [], "mealie.lan", Token, "mealie.url" },
        { [], "ftp://mealie.lan/", Token, "mealie.url" },
        { [], "http://user:pass@mealie.lan/", Token, "mealie.url" },
        { [], "http://mealie.lan/?a=1", Token, "mealie.url" },
        { [], "http://mealie.lan/#top", Token, "mealie.url" },
        { [], Url, new string('a', 2001), "mealie.token" },
        { [], Url, "secret token", "mealie.token" },
        { [], Url, "secret\ntoken", "mealie.token" },
        { [], Url, "secret\r\ntoken", "mealie.token" },
        { [], Url, "secret\u0001token", "mealie.token" },
        { [], Url, "secret\u007ftoken", "mealie.token" },
        { [], Url, "s\u00e9cret-token", "mealie.token" },
    };

    [Theory]
    [MemberData(nameof(InvalidSettings))]
    public async Task PutSettings_ValueOutsideLimits_ReturnsBadRequestAndSavesNothing(
        string[] baseTerms, string url, string token, string field)
    {
        // Arrange
        using var client = _factory.CreateLoggedInClient();

        // Act
        var response = await client.PutAsJsonAsync("/api/settings", Body(url, token, baseTerms));

        // Assert
        var problem = await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>();
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(field, Assert.Single(problem!.Errors).Key);
        Assert.False(string.IsNullOrEmpty(problem.Detail));
        Assert.DoesNotContain("cret", await response.Content.ReadAsStringAsync());
        Assert.False(File.Exists(_factory.SettingsPath));
    }

    [Fact]
    public async Task PostBatch_SavedBaseTerms_StartsEveryQueryWithThem()
    {
        // Arrange
        var source = new RecordingRecipeSource();
        using var client = _factory.CreateLoggedInClient(_factory.WithWebHostBuilder(host =>
            host.ConfigureTestServices(services => services.AddSingleton<IRecipeSource>(source))));
        await client.PutAsJsonAsync("/api/settings", new { baseTerms = new[] { "vegan" }, diet = (string?)null, mealie = (object?)null });

        // Act
        var response = await client.PostAsJsonAsync("/api/batch", new BatchRequest { Seed = 1 });

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotEmpty(source.Queries);
        Assert.All(source.Queries, query => Assert.StartsWith("vegan ", query));
    }

    [Fact]
    public async Task PutSettings_Diet_ReturnsItOnNextGet()
    {
        // Arrange
        using var client = _factory.CreateLoggedInClient();

        // Act
        var put = await client.PutAsJsonAsync("/api/settings", DietBody("vegetarian"));
        var settings = await client.GetFromJsonAsync<SettingsResponse>("/api/settings");

        // Assert
        Assert.Equal("vegetarian", (await put.Content.ReadFromJsonAsync<SettingsResponse>())!.Diet);
        Assert.Equal("vegetarian", settings!.Diet);
    }

    [Theory]
    [InlineData("")]
    [InlineData("Vegan")]
    [InlineData("gluten free")]
    public async Task PutSettings_UnknownDiet_ReturnsBadRequestAndSavesNothing(string diet)
    {
        // Arrange
        using var client = _factory.CreateLoggedInClient();

        // Act
        var response = await client.PutAsJsonAsync("/api/settings", DietBody(diet));

        // Assert
        var problem = await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>();
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("diet", Assert.Single(problem!.Errors).Key);
        Assert.Equal("The diet must be one of: pescatarian, vegetarian, vegan.", problem.Detail);
        Assert.False(File.Exists(_factory.SettingsPath));
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData("vegan", false)]
    public async Task PostNext_SavedDiet_ConsidersOnlyOptionsThatFitIt(string? diet, bool considersChicken)
    {
        // Arrange
        using var client = _factory.CreateLoggedInClient(
            _factory.WithWebHostBuilder(host => host.UseSetting("DebugMode", "true")));
        await client.PutAsJsonAsync("/api/settings", DietBody(diet));

        // Act
        var response = await client.PostAsJsonAsync("/api/quiz/next", new QuizRequest());

        // Assert
        var step = await response.Content.ReadFromJsonAsync<QuizStepResponse>();
        var mains = Assert.Single(step!.Debug!.Belief.Marginals, m => m.Dimension == "main");
        Assert.Equal(considersChicken, mains.Options.Single(o => o.OptionId == "chicken").Probability > 0);
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData("vegan", false)]
    public async Task PostBatch_SavedDiet_SearchesOnlyOptionsThatFitIt(string? diet, bool searchesChicken)
    {
        // Arrange
        var source = new RecordingRecipeSource();
        using var client = _factory.CreateLoggedInClient(_factory.WithWebHostBuilder(host =>
            host.ConfigureTestServices(services => services.AddSingleton<IRecipeSource>(source))));
        await client.PutAsJsonAsync("/api/settings", DietBody(diet));
        var request = new BatchRequest
        {
            Answers = [new("main:lentils", AnswerValues.No), new("main:tofu", AnswerValues.No)],
            Seed = 1,
        };

        // Act
        var response = await client.PostAsJsonAsync("/api/batch", request);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotEmpty(source.Queries);
        Assert.Equal(searchesChicken, source.Queries.Any(query => query.Contains("chicken")));
        Assert.All(source.Queries, query => Assert.Equal(diet is not null, query.StartsWith("vegan ")));
    }

    [Fact]
    public async Task PostNext_InvalidSettingsFile_ReturnsServerErrorWithDetail()
    {
        // Arrange
        await File.WriteAllTextAsync(_factory.SettingsPath, "not json");
        using var client = _factory.CreateLoggedInClient();

        // Act
        var response = await client.PostAsJsonAsync("/api/quiz/next", new QuizRequest());

        // Assert
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.StartsWith("Your settings couldn't be read or saved.", problem!.Detail);
    }

    [Fact]
    public async Task GetSettings_InvalidSettingsFile_ReturnsServerErrorWithDetail()
    {
        // Arrange
        await File.WriteAllTextAsync(_factory.SettingsPath, "not json");
        using var client = _factory.CreateLoggedInClient();

        // Act
        var response = await client.GetAsync("/api/settings");

        // Assert
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.StartsWith("Your settings couldn't be read or saved.", problem!.Detail);
    }

    [Fact]
    public async Task PostBatch_InvalidSettingsFile_ReturnsServerErrorWithDetail()
    {
        // Arrange
        await File.WriteAllTextAsync(_factory.SettingsPath, "not json");
        using var client = _factory.CreateLoggedInClient();

        // Act
        var response = await client.PostAsJsonAsync("/api/batch", new BatchRequest());

        // Assert
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.StartsWith("Your settings couldn't be read or saved.", problem!.Detail);
    }
}

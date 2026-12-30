using System.Net;
using System.Net.Http.Json;
using System.Text;
using Forkcast.Application.Mealie;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Forkcast.Api.Tests.Settings;

public sealed class MealieTestEndpointTests : IDisposable
{
    private const string Url = "http://mealie.lan:9000/";
    private const string Token = "secret-token";
    private const string Path = "/api/settings/mealie/test";

    private readonly ApiFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    private HttpClient CreateClient(IMealieClient mealie) =>
        _factory.CreateLoggedInClient(_factory.WithWebHostBuilder(host =>
            host.ConfigureTestServices(services => services.AddSingleton(mealie))));

    private static Task<HttpResponseMessage> SaveAsync(HttpClient client) =>
        client.PutAsJsonAsync("/api/settings", new { baseTerms = Array.Empty<string>(), diet = (string?)null, mealie = new { url = Url, token = Token } });

    [Fact]
    public async Task PostMealieTest_TypedValues_ReturnsUserNameAndSavesNothing()
    {
        // Arrange
        var mealie = new StubMealieClient();
        using var client = CreateClient(mealie);

        // Act
        var response = await client.PostAsJsonAsync(Path, new { url = "http://mealie.lan:9000/sub", token = Token });

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("""{"userName":"anna"}""", await response.Content.ReadAsStringAsync());
        Assert.Equal("http://mealie.lan:9000/sub/", Assert.Single(mealie.Connections).Url.AbsoluteUri);
        Assert.False(File.Exists(_factory.SettingsPath));
    }

    [Fact]
    public async Task PostMealieTest_SavedUrlWithoutToken_UsesSavedToken()
    {
        // Arrange
        var mealie = new StubMealieClient();
        using var client = CreateClient(mealie);
        await SaveAsync(client);

        // Act
        var response = await client.PostAsJsonAsync(Path, new { url = Url });

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(Token, Assert.Single(mealie.Connections).Token);
        Assert.DoesNotContain(Token, await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task PostMealieTest_NewUrlWithoutToken_ReturnsBadRequestAndCallsNothing()
    {
        // Arrange
        var mealie = new StubMealieClient();
        using var client = CreateClient(mealie);
        await SaveAsync(client);

        // Act
        var response = await client.PostAsJsonAsync(Path, new { url = "http://other.lan:9000/" });

        // Assert
        var problem = await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>();
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("Enter the API token for this Mealie address.", problem!.Detail);
        Assert.Empty(mealie.Connections);
    }

    [Theory]
    [InlineData("""{ "url": "https://mealie.lan/", "token": "t" }""", false)]
    [InlineData("""{ "url": "https://mealie.lan/", "token": "t", "allowUntrustedCertificates": true }""", true)]
    public async Task PostMealieTest_UntrustedCertificatesField_PassesItToTheClient(string body, bool expected)
    {
        // Arrange
        var mealie = new StubMealieClient();
        using var client = CreateClient(mealie);
        using var content = new StringContent(body, Encoding.UTF8, "application/json");

        // Act
        await client.PostAsync(Path, content);

        // Assert
        Assert.Equal(expected, Assert.Single(mealie.Connections).AllowUntrustedCertificates);
    }

    [Fact]
    public async Task PostMealieTest_TurningUntrustedCertificatesOnWithoutToken_CallsNothing()
    {
        // Arrange
        var mealie = new StubMealieClient();
        using var client = CreateClient(mealie);
        await SaveAsync(client);

        // Act
        var response = await client.PostAsJsonAsync(Path, new { url = Url, allowUntrustedCertificates = true });

        // Assert
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("Enter the API token again to allow untrusted certificates.", problem!.Detail);
        Assert.Empty(mealie.Connections);
    }

    [Theory]
    [InlineData(null, Token, "mealie.url")]
    [InlineData("mealie.lan", Token, "mealie.url")]
    [InlineData(Url, "secret token", "mealie.token")]
    public async Task PostMealieTest_InvalidValue_ReturnsBadRequestAndCallsNothing(
        string? url, string token, string field)
    {
        // Arrange
        var mealie = new StubMealieClient();
        using var client = CreateClient(mealie);

        // Act
        var response = await client.PostAsJsonAsync(Path, new { url, token });

        // Assert
        var problem = await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>();
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(field, Assert.Single(problem!.Errors).Key);
        Assert.Empty(mealie.Connections);
    }

    [Theory]
    [InlineData(MealieFailure.Unreachable, 502, "Can't reach Mealie at that address.")]
    [InlineData(
        MealieFailure.SecureConnectionFailed,
        502,
        "Couldn't make a secure connection to that address. Check that it uses https, or allow untrusted certificates if its certificate is self-signed.")]
    [InlineData(MealieFailure.TokenRejected, 422, "Mealie didn't accept the API token.")]
    [InlineData(MealieFailure.Redirected, 422, "That address redirects somewhere else. Use the final address.")]
    [InlineData(MealieFailure.NotMealie, 502, "That address didn't answer like Mealie.")]
    public async Task PostMealieTest_ClientFailure_ReturnsStatusWithDetail(
        MealieFailure failure, int status, string detail)
    {
        // Arrange
        using var client = CreateClient(new StubMealieClient(failure));

        // Act
        var response = await client.PostAsJsonAsync(Path, new { url = Url, token = Token });

        // Assert
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal(status, (int)response.StatusCode);
        Assert.Equal(detail, problem!.Detail);
        Assert.DoesNotContain(Token, await response.Content.ReadAsStringAsync());
    }
}

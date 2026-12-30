using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Forkcast.Api.Accounts;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Forkcast.Api.Tests.Accounts;

public sealed class AccountEndpointsTests : IDisposable
{
    private const string LoginRequired = "Please log in to continue.";
    private const string WrongLogin = "That username or password isn't right.";

    private readonly ApiFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    private static object Credentials(string userName = ApiFactory.UserName, string password = ApiFactory.Password) =>
        new { userName, password };

    private static async Task<string?> DetailAsync(HttpResponseMessage response)
    {
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        return (await response.Content.ReadFromJsonAsync<ProblemDetails>())!.Detail;
    }

    private WebApplicationFactory<Program> ShiftedBy(TimeSpan shift) =>
        _factory.WithWebHostBuilder(host => host.ConfigureTestServices(services =>
            services.Configure<CookieAuthenticationOptions>(
                CookieAuthenticationDefaults.AuthenticationScheme,
                options => options.TimeProvider = new ShiftedTimeProvider(shift))));

    [Theory]
    [InlineData("GET", "/api/settings")]
    [InlineData("PUT", "/api/settings")]
    [InlineData("POST", "/api/settings/mealie/test")]
    [InlineData("POST", "/api/quiz/next")]
    [InlineData("POST", "/api/batch")]
    [InlineData("POST", "/api/mealie/recipes")]
    [InlineData("DELETE", "/api/session")]
    public async Task SendAsync_WithoutALogin_ReturnsUnauthorizedWithDetail(string method, string path)
    {
        // Arrange
        using var client = _factory.CreateClient(new() { AllowAutoRedirect = false });
        using var request = new HttpRequestMessage(new HttpMethod(method), path)
        {
            Content = new StringContent("{}", Encoding.UTF8, "application/json"),
        };

        // Act
        var response = await client.SendAsync(request);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(LoginRequired, await DetailAsync(response));
        Assert.False(File.Exists(_factory.SettingsPath));
    }

    [Theory]
    [InlineData("/api/health")]
    [InlineData("/")]
    [InlineData("/index.html")]
    [InlineData("/some/page")]
    [InlineData("/app.js")]
    public async Task GetAsync_PublicPathWithoutALogin_ReturnsOk(string path)
    {
        // Arrange
        var webRoot = Directory.CreateDirectory(Path.Combine(Path.GetDirectoryName(_factory.AccountsPath)!, "web"));
        await File.WriteAllTextAsync(Path.Combine(webRoot.FullName, "index.html"), "<html></html>");
        await File.WriteAllTextAsync(Path.Combine(webRoot.FullName, "app.js"), "");
        using var client = _factory.WithWebHostBuilder(host => host.UseWebRoot(webRoot.FullName)).CreateClient();

        // Act
        var response = await client.GetAsync(path);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task GetSession_NoAccount_RequiresSetup()
    {
        // Arrange
        using var client = _factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/session");

        // Assert
        Assert.Equal("""{"setupRequired":true,"userName":null}""", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task PostSetup_FirstAccount_LogsIn()
    {
        // Arrange
        using var client = _factory.CreateClient();

        // Act
        var response = await client.PostAsJsonAsync("/api/setup", Credentials(" anna "));

        // Assert
        Assert.Equal("""{"setupRequired":false,"userName":"anna"}""", await response.Content.ReadAsStringAsync());
        var cookie = Assert.Single(response.Headers.GetValues("Set-Cookie")).ToLowerInvariant();
        Assert.StartsWith("forkcast.session=", cookie);
        Assert.Contains("httponly", cookie);
        Assert.Contains("samesite=strict", cookie);
        Assert.Contains("expires=", cookie);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/settings")).StatusCode);
    }

    [Fact]
    public async Task PostSetup_AccountExists_ReturnsConflictWithDetail()
    {
        // Arrange
        using var client = _factory.CreateClient();
        await client.PostAsJsonAsync("/api/setup", Credentials());
        var accounts = await File.ReadAllTextAsync(_factory.AccountsPath);
        using var other = _factory.CreateClient();

        // Act
        var response = await other.PostAsJsonAsync("/api/setup", Credentials("ben", "another password"));

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("An account already exists. Log in instead.", await DetailAsync(response));
        Assert.False(response.Headers.Contains("Set-Cookie"));
        Assert.Equal(accounts, await File.ReadAllTextAsync(_factory.AccountsPath));
    }

    [Fact]
    public async Task PostSetup_SimultaneousRequests_SucceedsExactlyOnce()
    {
        // Arrange
        using var client = _factory.CreateClient();

        // Act
        var responses = await Task.WhenAll(Enumerable.Range(0, 8)
            .Select(i => client.PostAsJsonAsync("/api/setup", Credentials($"user{i}"))));

        // Assert
        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.OK);
        Assert.Equal(7, responses.Count(r => r.StatusCode == HttpStatusCode.Conflict));
    }

    [Theory]
    [InlineData(null, "long enough", "userName")]
    [InlineData("  ", "long enough", "userName")]
    [InlineData("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", "long enough", "userName")]
    [InlineData("anna", null, "password")]
    [InlineData("anna", "short12", "password")]
    public async Task PostSetup_ValueOutsideLimits_ReturnsBadRequestAndCreatesNothing(
        string? userName, string? password, string field)
    {
        // Arrange
        using var client = _factory.CreateClient();

        // Act
        var response = await client.PostAsJsonAsync("/api/setup", new { userName, password });

        // Assert
        var problem = await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>();
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(field, Assert.Single(problem!.Errors).Key);
        Assert.Equal(problem.Errors[field][0], problem.Detail);
        Assert.False(File.Exists(_factory.AccountsPath));
    }

    [Theory]
    [InlineData(1, 8, HttpStatusCode.OK)]
    [InlineData(50, 128, HttpStatusCode.OK)]
    [InlineData(1, 129, HttpStatusCode.BadRequest)]
    public async Task PostSetup_LengthAtTheLimit_AcceptsOnlyUpToIt(
        int userNameLength, int passwordLength, HttpStatusCode expected)
    {
        // Arrange
        using var client = _factory.CreateClient();

        // Act
        var response = await client.PostAsJsonAsync(
            "/api/setup", Credentials(new string('a', userNameLength), new string('p', passwordLength)));

        // Assert
        Assert.Equal(expected, response.StatusCode);
    }

    [Fact]
    public async Task PostSession_RightPassword_LogsInAndDeleteSessionLogsOut()
    {
        // Arrange
        _ = _factory.SessionCookie;
        using var client = _factory.CreateClient();

        // Act
        var login = await client.PostAsJsonAsync("/api/session", Credentials("ANNA"));
        var loggedIn = await client.GetFromJsonAsync<SessionResponse>("/api/session");
        var logout = await client.DeleteAsync("/api/session");
        var loggedOut = await client.GetFromJsonAsync<SessionResponse>("/api/session");

        // Assert
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        Assert.Equal(new SessionResponse(false, "anna"), loggedIn);
        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        Assert.Equal(new SessionResponse(false, null), loggedOut);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/settings")).StatusCode);
    }

    [Theory]
    [InlineData("anna", "wrong password")]
    [InlineData("anna", "short")]
    [InlineData("ben", ApiFactory.Password)]
    public async Task PostSession_WrongLogin_ReturnsUnauthorizedWithDetail(string userName, string password)
    {
        // Arrange
        _ = _factory.SessionCookie;
        using var client = _factory.CreateClient();

        // Act
        var response = await client.PostAsJsonAsync("/api/session", Credentials(userName, password));

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(WrongLogin, await DetailAsync(response));
        Assert.False(response.Headers.Contains("Set-Cookie"));
    }

    [Theory]
    [InlineData("""{ "password": "long enough" }""", "Enter your username.")]
    [InlineData("""{ "userName": "anna" }""", "Enter your password.")]
    public async Task PostSession_ValueMissing_ReturnsBadRequestWithDetail(string body, string detail)
    {
        // Arrange
        using var client = _factory.CreateClient();
        using var content = new StringContent(body, Encoding.UTF8, "application/json");

        // Act
        var response = await client.PostAsync("/api/session", content);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(detail, await DetailAsync(response));
    }

    [Fact]
    public async Task PostSession_EleventhAttempt_ReturnsTooManyRequestsWithDetail()
    {
        // Arrange
        _ = _factory.SessionCookie;
        using var application = _factory.WithWebHostBuilder(_ => { });
        using var client = application.CreateClient();
        var attempts = new List<HttpStatusCode>
        {
            (await client.PostAsJsonAsync("/api/setup", Credentials())).StatusCode,
        };
        for (var i = 0; i < 9; i++)
        {
            attempts.Add((await client.PostAsJsonAsync("/api/session", Credentials(password: "wrong password"))).StatusCode);
        }

        // Act
        var login = await client.PostAsJsonAsync("/api/session", Credentials());
        var setup = await client.PostAsJsonAsync("/api/setup", Credentials());

        // Assert
        Assert.DoesNotContain(HttpStatusCode.TooManyRequests, attempts);
        Assert.Equal(HttpStatusCode.TooManyRequests, login.StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, setup.StatusCode);
        Assert.Equal("Too many attempts. Wait a minute and try again.", await DetailAsync(login));
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/session")).StatusCode);
    }

    [Fact]
    public async Task GetSettings_CookieOfADeletedAccount_ReturnsUnauthorized()
    {
        // Arrange
        using var client = _factory.CreateLoggedInClient();
        File.Delete(_factory.AccountsPath);

        // Act
        var response = await client.GetAsync("/api/settings");
        var session = await client.GetFromJsonAsync<SessionResponse>("/api/session");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(LoginRequired, await DetailAsync(response));
        Assert.Equal(new SessionResponse(true, null), session);
    }

    [Fact]
    public async Task GetSettings_CookieOfAReplacedAccount_ReturnsUnauthorized()
    {
        // Arrange
        using var client = _factory.CreateLoggedInClient();
        File.Delete(_factory.AccountsPath);
        using var other = _factory.CreateClient();
        await other.PostAsJsonAsync("/api/setup", Credentials());

        // Act
        var response = await client.GetAsync("/api/settings");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("GET", "/api/settings")]
    [InlineData("GET", "/api/session")]
    public async Task SendAsync_CookieAndDamagedAccountsFile_ReturnsServerErrorWithDetail(string method, string path)
    {
        // Arrange
        using var client = _factory.CreateLoggedInClient();
        await File.WriteAllTextAsync(_factory.AccountsPath, "not json");
        using var request = new HttpRequestMessage(new HttpMethod(method), path);

        // Act
        var response = await client.SendAsync(request);

        // Assert
        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.StartsWith("Your account couldn't be read or saved.", await DetailAsync(response));
    }

    [Theory]
    [InlineData("GET", "/api/session")]
    [InlineData("POST", "/api/session")]
    [InlineData("POST", "/api/setup")]
    public async Task SendAsync_DamagedAccountsFileWithoutALogin_ReturnsServerErrorAndKeepsTheFile(
        string method, string path)
    {
        // Arrange
        await File.WriteAllTextAsync(_factory.AccountsPath, "not json");
        using var client = _factory.CreateClient();
        using var request = new HttpRequestMessage(new HttpMethod(method), path)
        {
            Content = JsonContent.Create(Credentials()),
        };

        // Act
        var response = await client.SendAsync(request);

        // Assert
        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.StartsWith("Your account couldn't be read or saved.", await DetailAsync(response));
        Assert.Equal("not json", await File.ReadAllTextAsync(_factory.AccountsPath));
    }

    [Fact]
    public async Task GetSettings_SecondApplicationWithTheSameFiles_KeepsTheLogin()
    {
        // Arrange
        _ = _factory.SessionCookie;
        using var second = _factory.WithWebHostBuilder(_ => { });
        using var client = _factory.CreateLoggedInClient(second);

        // Act
        var response = await client.GetAsync("/api/settings");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotEmpty(Directory.GetFiles(_factory.KeysPath, "key-*.xml"));
    }

    [Fact]
    public void CreateClient_FirstLogin_KeepsTheKeysReadableByTheOwnerOnly()
    {
        // Arrange
        const UnixFileMode ownerOnly = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;

        // Act
        using var client = _factory.CreateLoggedInClient();

        // Assert
        if (!OperatingSystem.IsWindows())
        {
            Assert.Equal(ownerOnly, File.GetUnixFileMode(_factory.KeysPath));
        }
    }

    [Theory]
    [InlineData(10, HttpStatusCode.OK, true)]
    [InlineData(31, HttpStatusCode.Unauthorized, false)]
    public async Task GetSettings_DaysAfterTheLastVisit_RenewsOrEndsTheLogin(
        int days, HttpStatusCode expected, bool isRenewed)
    {
        // Arrange
        _ = _factory.SessionCookie;
        using var later = ShiftedBy(TimeSpan.FromDays(days));
        using var client = _factory.CreateLoggedInClient(later);

        // Act
        var response = await client.GetAsync("/api/settings");

        // Assert
        Assert.Equal(expected, response.StatusCode);
        Assert.Equal(isRenewed, response.Headers.Contains("Set-Cookie"));
    }

    [Fact]
    public async Task SendAsync_AccountRequests_NeverReturnThePasswordHash()
    {
        // Arrange
        using var client = _factory.CreateClient();
        var responses = new List<HttpResponseMessage> { await client.PostAsJsonAsync("/api/setup", Credentials()) };
        using var file = JsonDocument.Parse(await File.ReadAllTextAsync(_factory.AccountsPath));
        var hash = file.RootElement.GetProperty("accounts")[0].GetProperty("passwordHash").GetString()!;

        // Act
        responses.Add(await client.GetAsync("/api/session"));
        responses.Add(await client.PostAsJsonAsync("/api/session", Credentials()));
        responses.Add(await client.PostAsJsonAsync("/api/setup", Credentials()));

        // Assert
        foreach (var response in responses)
        {
            var body = await response.Content.ReadAsStringAsync();
            Assert.DoesNotContain(hash, body);
            Assert.DoesNotContain(ApiFactory.Password, body);
        }
    }
}

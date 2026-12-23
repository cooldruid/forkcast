using Forkcast.Application.Mealie;
using Forkcast.Application.Settings;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Forkcast.Infrastructure.Mealie.Tests;

public class MealieServiceCollectionExtensionsTests
{
    private const string Token = "secret-token";

    private static readonly string User = LoopbackServer.Response(
        "200 OK", """{ "username": "anna" }""", "Set-Cookie: session=1; Path=/");

    private static ServiceProvider CreateServices(ILoggerProvider? logs = null) =>
        new ServiceCollection()
            .AddLogging(logging =>
            {
                logging.SetMinimumLevel(LogLevel.Trace);
                if (logs is not null)
                {
                    logging.AddProvider(logs);
                }
            })
            .AddMealieClient()
            .BuildServiceProvider();

    private static Task<string> TestAsync(IServiceProvider services, Uri url, bool allowUntrusted = false) =>
        services.GetRequiredService<IMealieClient>().TestAsync(
            new MealieConnection { Url = url, Token = Token, AllowUntrustedCertificates = allowUntrusted },
            CancellationToken.None);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AddMealieClient_Redirect_DoesNotFollowIt(bool allowUntrusted)
    {
        // Arrange
        await using var server = new LoopbackServer(LoopbackServer.Response("302 Found", "", "Location: /elsewhere"));
        await using var services = CreateServices();

        // Act
        var exception = await Record.ExceptionAsync(() => TestAsync(services, server.Url, allowUntrusted));

        // Assert
        Assert.Equal(MealieFailure.Redirected, Assert.IsType<MealieConnectionException>(exception).Failure);
        Assert.Single(server.Requests);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AddMealieClient_ResponseSettingACookie_DoesNotSendItBack(bool allowUntrusted)
    {
        // Arrange
        await using var server = new LoopbackServer(User);
        await using var services = CreateServices();
        await TestAsync(services, server.Url, allowUntrusted);

        // Act
        await TestAsync(services, server.Url, allowUntrusted);

        // Assert
        Assert.Equal(2, server.Requests.Count);
        Assert.DoesNotContain("Cookie:", server.Requests[1]);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AddMealieClient_OversizedResponse_ThrowsNotMealie(bool allowUntrusted)
    {
        // Arrange
        var body = $$"""{ "username": "anna", "padding": "{{new string('a', 300_000)}}" }""";
        await using var server = new LoopbackServer(LoopbackServer.Response("200 OK", body));
        await using var services = CreateServices();

        // Act
        var exception = await Record.ExceptionAsync(() => TestAsync(services, server.Url, allowUntrusted));

        // Assert
        Assert.Equal(MealieFailure.NotMealie, Assert.IsType<MealieConnectionException>(exception).Failure);
    }

    [Fact]
    public async Task AddMealieClient_InvalidStatusLine_ThrowsNotMealieWithoutTheResponse()
    {
        // Arrange
        await using var server = new LoopbackServer("private-body\r\n\r\n");
        await using var services = CreateServices();

        // Act
        var exception = await Record.ExceptionAsync(() => TestAsync(services, server.Url));

        // Assert
        Assert.Equal(MealieFailure.NotMealie, Assert.IsType<MealieConnectionException>(exception).Failure);
        Assert.DoesNotContain("private-body", exception.ToString());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AddMealieClient_HttpsToAPlainHttpServer_ThrowsSecureConnectionFailed(bool allowUntrusted)
    {
        // Arrange
        await using var server = new LoopbackServer(User);
        await using var services = CreateServices();
        var url = new UriBuilder(server.Url) { Scheme = Uri.UriSchemeHttps }.Uri;

        // Act
        var exception = await Record.ExceptionAsync(() => TestAsync(services, url, allowUntrusted));

        // Assert
        Assert.Equal(
            MealieFailure.SecureConnectionFailed, Assert.IsType<MealieConnectionException>(exception).Failure);
        Assert.DoesNotContain(Token, exception.ToString());
    }

    [Fact]
    public async Task AddMealieClient_NothingListening_ThrowsUnreachable()
    {
        // Arrange
        var server = new LoopbackServer(User);
        await server.DisposeAsync();
        await using var services = CreateServices();

        // Act
        var exception = await Record.ExceptionAsync(() => TestAsync(services, server.Url));

        // Assert
        Assert.Equal(MealieFailure.Unreachable, Assert.IsType<MealieConnectionException>(exception).Failure);
        Assert.DoesNotContain(Token, exception.ToString());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AddMealieClient_TraceLogging_NeverLogsTheTokenOrBody(bool allowUntrusted)
    {
        // Arrange
        using var logs = new RecordingLoggerProvider();
        await using var server = new LoopbackServer(User);
        await using var services = CreateServices(logs);

        // Act
        await TestAsync(services, server.Url, allowUntrusted);

        // Assert
        Assert.DoesNotContain(logs.Lines, line => line.StartsWith("System.Net.Http.HttpClient", StringComparison.Ordinal));
        Assert.DoesNotContain(logs.Lines, line => line.Contains(Token) || line.Contains("anna"));
    }

    [Fact]
    public async Task AddMealieClient_SelfSignedCertificate_ThrowsSecureConnectionFailed()
    {
        // Arrange
        await using var server = new HttpsLoopbackServer("""{ "username": "anna" }""");
        await using var services = CreateServices();

        // Act
        var exception = await Record.ExceptionAsync(() => TestAsync(services, server.Url));

        // Assert
        Assert.Equal(
            MealieFailure.SecureConnectionFailed, Assert.IsType<MealieConnectionException>(exception).Failure);
        Assert.Empty(server.Requests);
    }

    [Fact]
    public async Task AddMealieClient_SelfSignedCertificateAllowed_ReturnsUserName()
    {
        // Arrange
        await using var server = new HttpsLoopbackServer("""{ "username": "anna" }""");
        await using var services = CreateServices();

        // Act
        var userName = await TestAsync(services, server.Url, allowUntrusted: true);

        // Assert
        Assert.Equal("anna", userName);
        Assert.Contains($"Authorization: Bearer {Token}", Assert.Single(server.Requests));
    }

    [Fact]
    public async Task AddMealieClient_StrictCallAfterAnAllowedOne_IsStillRefused()
    {
        // Arrange
        await using var server = new HttpsLoopbackServer("""{ "username": "anna" }""");
        await using var services = CreateServices();
        await TestAsync(services, server.Url, allowUntrusted: true);
        await TestAsync(services, server.Url, allowUntrusted: true);
        var connectionsWhenAllowed = server.Connections;

        // Act
        var exception = await Record.ExceptionAsync(() => TestAsync(services, server.Url));

        // Assert
        Assert.Equal(1, connectionsWhenAllowed);
        Assert.Equal(
            MealieFailure.SecureConnectionFailed, Assert.IsType<MealieConnectionException>(exception).Failure);
        Assert.Equal(2, server.Requests.Count);
    }

    [Fact]
    public async Task AddMealieClient_AllowedCallAfterARefusedOne_ReturnsUserName()
    {
        // Arrange
        await using var server = new HttpsLoopbackServer("""{ "username": "anna" }""");
        await using var services = CreateServices();
        await Assert.ThrowsAsync<MealieConnectionException>(() => TestAsync(services, server.Url));

        // Act
        var userName = await TestAsync(services, server.Url, allowUntrusted: true);

        // Assert
        Assert.Equal("anna", userName);
    }
}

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

    private static Task<string> TestAsync(IServiceProvider services, Uri url) =>
        services.GetRequiredService<IMealieClient>()
            .TestAsync(new MealieConnection { Url = url, Token = Token }, CancellationToken.None);

    [Fact]
    public async Task AddMealieClient_Redirect_DoesNotFollowIt()
    {
        // Arrange
        await using var server = new LoopbackServer(LoopbackServer.Response("302 Found", "", "Location: /elsewhere"));
        await using var services = CreateServices();

        // Act
        var exception = await Record.ExceptionAsync(() => TestAsync(services, server.Url));

        // Assert
        Assert.Equal(MealieFailure.Redirected, Assert.IsType<MealieConnectionException>(exception).Failure);
        Assert.Single(server.Requests);
    }

    [Fact]
    public async Task AddMealieClient_ResponseSettingACookie_DoesNotSendItBack()
    {
        // Arrange
        await using var server = new LoopbackServer(User);
        await using var services = CreateServices();
        await TestAsync(services, server.Url);

        // Act
        await TestAsync(services, server.Url);

        // Assert
        Assert.Equal(2, server.Requests.Count);
        Assert.DoesNotContain("Cookie:", server.Requests[1]);
    }

    [Fact]
    public async Task AddMealieClient_OversizedResponse_ThrowsNotMealie()
    {
        // Arrange
        var body = $$"""{ "username": "anna", "padding": "{{new string('a', 300_000)}}" }""";
        await using var server = new LoopbackServer(LoopbackServer.Response("200 OK", body));
        await using var services = CreateServices();

        // Act
        var exception = await Record.ExceptionAsync(() => TestAsync(services, server.Url));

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

    [Fact]
    public async Task AddMealieClient_HttpsToAPlainHttpServer_ThrowsSecureConnectionFailed()
    {
        // Arrange
        await using var server = new LoopbackServer(User);
        await using var services = CreateServices();
        var url = new UriBuilder(server.Url) { Scheme = Uri.UriSchemeHttps }.Uri;

        // Act
        var exception = await Record.ExceptionAsync(() => TestAsync(services, url));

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

    [Fact]
    public async Task AddMealieClient_TraceLogging_NeverLogsTheTokenOrBody()
    {
        // Arrange
        using var logs = new RecordingLoggerProvider();
        await using var server = new LoopbackServer(User);
        await using var services = CreateServices(logs);

        // Act
        await TestAsync(services, server.Url);

        // Assert
        Assert.DoesNotContain(logs.Lines, line => line.StartsWith("System.Net.Http.HttpClient", StringComparison.Ordinal));
        Assert.DoesNotContain(logs.Lines, line => line.Contains(Token) || line.Contains("anna"));
    }
}

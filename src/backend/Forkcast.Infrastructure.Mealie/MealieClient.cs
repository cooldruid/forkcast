using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Forkcast.Application.Mealie;
using Forkcast.Application.Settings;

namespace Forkcast.Infrastructure.Mealie;

internal sealed class MealieClient(IHttpClientFactory clients) : IMealieClient
{
    public const string StrictClientName = "Mealie";
    public const string UntrustedCertificatesClientName = "MealieUntrustedCertificates";

    public async Task<string> TestAsync(MealieConnection connection, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(connection);

        using var response = await GetSelfAsync(connection, cancellationToken);
        return response.StatusCode switch
        {
            HttpStatusCode.OK => await ReadUserNameAsync(connection, response, cancellationToken),
            HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden =>
                throw Failure(MealieFailure.TokenRejected, connection, response.StatusCode),
            >= HttpStatusCode.MultipleChoices and < HttpStatusCode.BadRequest =>
                throw Failure(MealieFailure.Redirected, connection, response.StatusCode),
            _ => throw Failure(MealieFailure.NotMealie, connection, response.StatusCode),
        };
    }

    private async Task<HttpResponseMessage> GetSelfAsync(
        MealieConnection connection, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(connection.Url, "api/users/self"));
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", connection.Token);

        using var client = clients.CreateClient(
            connection.AllowUntrustedCertificates ? UntrustedCertificatesClientName : StrictClientName);

        try
        {
            return await client.SendAsync(request, cancellationToken);
        }
        catch (HttpRequestException exception) when (exception.HttpRequestError
            is HttpRequestError.NameResolutionError or HttpRequestError.ConnectionError)
        {
            throw new MealieConnectionException(
                MealieFailure.Unreachable, $"Could not connect to Mealie at {connection.Url.Authority}.", exception);
        }
        catch (HttpRequestException exception) when (exception.HttpRequestError is HttpRequestError.SecureConnectionError)
        {
            throw new MealieConnectionException(
                MealieFailure.SecureConnectionFailed,
                $"Could not make a secure connection to Mealie at {connection.Url.Authority}.",
                exception);
        }
        catch (HttpRequestException exception)
        {
            throw new MealieConnectionException(
                MealieFailure.NotMealie,
                $"Unusable response from {connection.Url.Authority} ({exception.HttpRequestError}).");
        }
        catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            throw new MealieConnectionException(
                MealieFailure.Unreachable, $"Mealie at {connection.Url.Authority} did not answer in time.", exception);
        }
    }

    private static async Task<string> ReadUserNameAsync(
        MealieConnection connection, HttpResponseMessage response, CancellationToken cancellationToken)
    {
        MealieUser? user;
        try
        {
            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            user = await JsonSerializer.DeserializeAsync<MealieUser>(
                stream, JsonSerializerOptions.Web, cancellationToken);
        }
        catch (JsonException)
        {
            throw new MealieConnectionException(
                MealieFailure.NotMealie, $"{connection.Url.Authority} did not answer with a Mealie user.");
        }

        return string.IsNullOrWhiteSpace(user?.Username)
            ? throw new MealieConnectionException(
                MealieFailure.NotMealie, $"{connection.Url.Authority} did not answer with a user name.")
            : user.Username;
    }

    private static MealieConnectionException Failure(
        MealieFailure failure, MealieConnection connection, HttpStatusCode status) =>
        new(failure, $"Mealie at {connection.Url.Authority} answered with status {(int)status}.");
}

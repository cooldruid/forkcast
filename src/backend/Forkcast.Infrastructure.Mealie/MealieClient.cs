using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Forkcast.Application.Mealie;
using Forkcast.Application.Settings;

namespace Forkcast.Infrastructure.Mealie;

internal sealed class MealieClient(IHttpClientFactory clients) : IMealieClient
{
    public const string StrictClientName = "Mealie";
    public const string UntrustedCertificatesClientName = "MealieUntrustedCertificates";

    private static readonly TimeSpan ImportTimeout = TimeSpan.FromSeconds(60);

    public async Task<string> TestAsync(MealieConnection connection, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(connection);

        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(connection.Url, "api/users/self"));
        using var response = await SendAsync(connection, request, cancellationToken);
        if (response.StatusCode != HttpStatusCode.OK)
        {
            throw UnexpectedStatus(connection, response.StatusCode);
        }

        var user = await ReadJsonAsync<MealieUser>(connection, response, "a Mealie user", cancellationToken);
        return string.IsNullOrWhiteSpace(user?.Username)
            ? throw new MealieConnectionException(
                MealieFailure.NotMealie, $"{connection.Url.Authority} did not answer with a user name.")
            : user.Username;
    }

    public async Task<bool> HasRecipeAsync(
        MealieConnection connection, Uri recipeUrl, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(connection);
        ArgumentNullException.ThrowIfNull(recipeUrl);

        var filter = Uri.EscapeDataString($"orgURL = \"{recipeUrl.AbsoluteUri}\"");
        using var request = new HttpRequestMessage(
            HttpMethod.Get, new Uri(connection.Url, $"api/recipes?perPage=1&queryFilter={filter}"));
        using var response = await SendAsync(connection, request, cancellationToken);
        if (response.StatusCode != HttpStatusCode.OK)
        {
            throw UnexpectedStatus(connection, response.StatusCode);
        }

        var page = await ReadJsonAsync<MealieRecipePage>(connection, response, "a recipe list", cancellationToken);
        return page?.Total is { } total
            ? total > 0
            : throw new MealieConnectionException(
                MealieFailure.NotMealie, $"{connection.Url.Authority} did not answer with a recipe count.");
    }

    public async Task<string> ImportRecipeAsync(
        MealieConnection connection, Uri recipeUrl, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(connection);
        ArgumentNullException.ThrowIfNull(recipeUrl);

        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(connection.Url, "api/recipes/create/url"))
        {
            Content = JsonContent.Create(
                new { url = recipeUrl.AbsoluteUri, includeTags = false, includeCategories = false }),
        };

        HttpResponseMessage response;
        try
        {
            response = await SendAsync(connection, request, cancellationToken, ImportTimeout);
        }
        catch (MealieConnectionException exception) when (exception.InnerException is OperationCanceledException)
        {
            throw new MealieConnectionException(
                MealieFailure.ImportTimedOut,
                $"Mealie at {connection.Url.Authority} did not finish the import in time.",
                exception);
        }

        using (response)
        {
            if (response.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.RequestTimeout
                or HttpStatusCode.UnprocessableEntity or >= HttpStatusCode.InternalServerError)
            {
                throw Failure(MealieFailure.ImportFailed, connection, response.StatusCode);
            }

            if (response.StatusCode != HttpStatusCode.Created)
            {
                throw UnexpectedStatus(connection, response.StatusCode);
            }

            var slug = await ReadJsonAsync<string>(connection, response, "a recipe name", cancellationToken);
            return string.IsNullOrWhiteSpace(slug)
                ? throw new MealieConnectionException(
                    MealieFailure.NotMealie, $"{connection.Url.Authority} did not answer with a recipe name.")
                : slug;
        }
    }

    public async Task TagRecipeAsync(
        MealieConnection connection, string slug, string tag, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(connection);
        ArgumentException.ThrowIfNullOrWhiteSpace(slug);
        ArgumentException.ThrowIfNullOrWhiteSpace(tag);

        try
        {
            var saved = await FindTagAsync(connection, tag, cancellationToken)
                ?? await CreateTagAsync(connection, tag, cancellationToken);
            await AttachTagAsync(connection, slug, saved, cancellationToken);
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            throw new MealieConnectionException(
                MealieFailure.TaggingFailed,
                $"Could not tag a recipe in Mealie at {connection.Url.Authority}.",
                exception);
        }
    }

    private async Task<MealieTag?> FindTagAsync(
        MealieConnection connection, string tag, CancellationToken cancellationToken)
    {
        var filter = Uri.EscapeDataString($"slug = \"{tag}\"");
        using var request = new HttpRequestMessage(
            HttpMethod.Get, new Uri(connection.Url, $"api/organizers/tags?perPage=1&queryFilter={filter}"));
        using var response = await SendAsync(connection, request, cancellationToken);
        if (response.StatusCode != HttpStatusCode.OK)
        {
            throw UnexpectedStatus(connection, response.StatusCode);
        }

        var page = await ReadJsonAsync<MealieTagPage>(connection, response, "a tag list", cancellationToken);
        return page?.Items switch
        {
            null => throw new MealieConnectionException(
                MealieFailure.NotMealie, $"{connection.Url.Authority} did not answer with a tag list."),
            [] => null,
            [var found, ..] => RequireAllFields(connection, found),
        };
    }

    private async Task<MealieTag> CreateTagAsync(
        MealieConnection connection, string tag, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(connection.Url, "api/organizers/tags"))
        {
            Content = JsonContent.Create(new { name = tag }),
        };
        using var response = await SendAsync(connection, request, cancellationToken);
        if (response.StatusCode != HttpStatusCode.Created)
        {
            return await FindTagAsync(connection, tag, cancellationToken)
                ?? throw UnexpectedStatus(connection, response.StatusCode);
        }

        var created = await ReadJsonAsync<MealieTag>(connection, response, "a tag", cancellationToken);
        return RequireAllFields(connection, created);
    }

    private async Task AttachTagAsync(
        MealieConnection connection, string slug, MealieTag tag, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Post, new Uri(connection.Url, "api/recipes/bulk-actions/tag"))
        {
            Content = JsonContent.Create(new { recipes = new[] { slug }, tags = new[] { tag } }),
        };
        using var response = await SendAsync(connection, request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw UnexpectedStatus(connection, response.StatusCode);
        }
    }

    private static MealieTag RequireAllFields(MealieConnection connection, MealieTag? tag) =>
        tag is { Id: not null, GroupId: not null }
        && !string.IsNullOrWhiteSpace(tag.Name)
        && !string.IsNullOrWhiteSpace(tag.Slug)
            ? tag
            : throw new MealieConnectionException(
                MealieFailure.NotMealie, $"{connection.Url.Authority} did not answer with a complete tag.");

    private async Task<HttpResponseMessage> SendAsync(
        MealieConnection connection,
        HttpRequestMessage request,
        CancellationToken cancellationToken,
        TimeSpan? timeout = null)
    {
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", connection.Token);

        using var client = clients.CreateClient(
            connection.AllowUntrustedCertificates ? UntrustedCertificatesClientName : StrictClientName);
        if (timeout is { } value)
        {
            client.Timeout = value;
        }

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

    private static async Task<T?> ReadJsonAsync<T>(
        MealieConnection connection,
        HttpResponseMessage response,
        string expected,
        CancellationToken cancellationToken)
    {
        try
        {
            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            return await JsonSerializer.DeserializeAsync<T>(stream, JsonSerializerOptions.Web, cancellationToken);
        }
        catch (JsonException)
        {
            throw new MealieConnectionException(
                MealieFailure.NotMealie, $"{connection.Url.Authority} did not answer with {expected}.");
        }
    }

    private static MealieConnectionException UnexpectedStatus(MealieConnection connection, HttpStatusCode status) =>
        Failure(
            status switch
            {
                HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden => MealieFailure.TokenRejected,
                >= HttpStatusCode.MultipleChoices and < HttpStatusCode.BadRequest => MealieFailure.Redirected,
                _ => MealieFailure.NotMealie,
            },
            connection,
            status);

    private static MealieConnectionException Failure(
        MealieFailure failure, MealieConnection connection, HttpStatusCode status) =>
        new(failure, $"Mealie at {connection.Url.Authority} answered with status {(int)status}.");
}

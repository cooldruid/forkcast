using Forkcast.Application.Settings;

namespace Forkcast.Api.Settings;

public sealed class MealieRequest
{
    public const int MaxTokenLength = 2000;

    public string? Url { get; init; }
    public string? Token { get; init; }
    public bool AllowUntrustedCertificates { get; init; }

    public void AddErrors(Dictionary<string, string[]> errors)
    {
        if (!IsValidUrl(Url))
        {
            errors["mealie.url"] = ["The Mealie URL must be a full http or https address, without a user name, '?' or '#'."];
        }

        if (Token?.Length > MaxTokenLength)
        {
            errors["mealie.token"] = [$"The API token can be at most {MaxTokenLength} characters."];
        }
        else if (Token?.Trim().Any(c => c is < '!' or > '~') == true)
        {
            errors["mealie.token"] = ["The API token can't contain spaces, line breaks or special characters. Copy it again from Mealie."];
        }
    }

    public MealieUpdate ToUpdate() => new()
    {
        Url = new Uri(Url!),
        Token = Token,
        AllowUntrustedCertificates = AllowUntrustedCertificates,
    };

    private static bool IsValidUrl(string? value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var url)
        && (url.Scheme == Uri.UriSchemeHttp || url.Scheme == Uri.UriSchemeHttps)
        && url.UserInfo.Length == 0
        && url.Query.Length == 0
        && url.Fragment.Length == 0;
}

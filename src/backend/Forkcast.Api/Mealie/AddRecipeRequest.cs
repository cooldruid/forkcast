using System.Diagnostics.CodeAnalysis;

namespace Forkcast.Api.Mealie;

public sealed class AddRecipeRequest
{
    public const int MaxUrlLength = 2000;

    public string? Url { get; init; }

    public bool TryGetRecipeUrl([NotNullWhen(true)] out Uri? recipeUrl) =>
        Uri.TryCreate(Url, UriKind.Absolute, out recipeUrl)
        && Url.Length <= MaxUrlLength
        && (recipeUrl.Scheme == Uri.UriSchemeHttp || recipeUrl.Scheme == Uri.UriSchemeHttps)
        && recipeUrl.UserInfo.Length == 0;
}

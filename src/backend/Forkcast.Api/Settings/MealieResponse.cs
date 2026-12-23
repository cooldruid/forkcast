using Forkcast.Application.Settings;

namespace Forkcast.Api.Settings;

public sealed record MealieResponse(string Url, bool HasToken, bool AllowUntrustedCertificates)
{
    public static MealieResponse From(MealieConnection connection) =>
        new(connection.Url.AbsoluteUri, connection.Token.Length > 0, connection.AllowUntrustedCertificates);
}

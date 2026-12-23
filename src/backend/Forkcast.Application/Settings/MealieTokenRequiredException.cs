namespace Forkcast.Application.Settings;

public sealed class MealieTokenRequiredException(bool allowingUntrustedCertificates = false)
    : Exception("A Mealie connection that can't reuse a saved token was given without a token.")
{
    public bool AllowingUntrustedCertificates { get; } = allowingUntrustedCertificates;
}

namespace Forkcast.Application.Settings;

public sealed class MealieUpdate
{
    public required Uri Url { get; init; }
    public string? Token { get; init; }
    public bool AllowUntrustedCertificates { get; init; }
}

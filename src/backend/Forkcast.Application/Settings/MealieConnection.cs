namespace Forkcast.Application.Settings;

public sealed record MealieConnection
{
    public required Uri Url { get; init; }
    public required string Token { get; init; }
    public bool AllowUntrustedCertificates { get; init; }

    public override string ToString() => $"{nameof(MealieConnection)} {{ {nameof(Url)} = {Url} }}";
}

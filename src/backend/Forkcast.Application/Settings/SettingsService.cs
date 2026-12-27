namespace Forkcast.Application.Settings;

public sealed class SettingsService(ISettingsStore store)
{
    private readonly SemaphoreSlim _updateLock = new(1, 1);

    public Task<AppSettings> GetAsync(CancellationToken cancellationToken) => store.LoadAsync(cancellationToken);

    public async Task<AppSettings> UpdateAsync(SettingsUpdate update, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(update);

        await _updateLock.WaitAsync(cancellationToken);
        try
        {
            var current = await store.LoadAsync(cancellationToken);
            var settings = new AppSettings
            {
                BaseTerms = [.. update.BaseTerms.Select(t => t.Trim()).Distinct(StringComparer.OrdinalIgnoreCase)],
                Diet = update.Diet,
                Mealie = update.Mealie is { } mealie ? Resolve(mealie, current.Mealie) : null,
            };
            await store.SaveAsync(settings, cancellationToken);
            return settings;
        }
        finally
        {
            _updateLock.Release();
        }
    }

    public async Task<MealieConnection> ResolveMealieAsync(MealieUpdate update, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(update);

        var current = await store.LoadAsync(cancellationToken);
        return Resolve(update, current.Mealie);
    }

    private static MealieConnection Resolve(MealieUpdate update, MealieConnection? saved)
    {
        var url = Normalize(update.Url);
        var token = string.IsNullOrWhiteSpace(update.Token) ? null : update.Token.Trim();

        if (token is null && saved is not null && Normalize(saved.Url).AbsoluteUri == url.AbsoluteUri)
        {
            token = update.AllowUntrustedCertificates && !saved.AllowUntrustedCertificates
                ? throw new MealieTokenRequiredException(allowingUntrustedCertificates: true)
                : saved.Token;
        }

        return new MealieConnection
        {
            Url = url,
            Token = token ?? throw new MealieTokenRequiredException(),
            AllowUntrustedCertificates = update.AllowUntrustedCertificates,
        };
    }

    private static Uri Normalize(Uri url)
    {
        var path = url.GetLeftPart(UriPartial.Path);
        return new Uri(path.EndsWith('/') ? path : $"{path}/");
    }
}

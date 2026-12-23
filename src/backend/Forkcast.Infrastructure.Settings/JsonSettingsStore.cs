using System.Text.Json;
using System.Text.Json.Serialization;
using Forkcast.Application.Settings;

namespace Forkcast.Infrastructure.Settings;

internal sealed class JsonSettingsStore(SettingsStorageOptions options) : ISettingsStore
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        RespectNullableAnnotations = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    };

    public async Task<AppSettings> LoadAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using var stream = File.OpenRead(options.Path);
            var settings = await JsonSerializer.DeserializeAsync<AppSettings>(
                stream, SerializerOptions, cancellationToken);

            return settings is not null && IsValid(settings)
                ? settings
                : throw new SettingsStorageException($"The settings file '{options.Path}' has invalid values.");
        }
        catch (Exception exception) when (exception is FileNotFoundException or DirectoryNotFoundException)
        {
            return new AppSettings();
        }
        catch (JsonException exception)
        {
            throw new SettingsStorageException(
                $"The settings file '{options.Path}' is not valid JSON for settings "
                + $"(line {exception.LineNumber}, byte {exception.BytePositionInLine}).");
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new SettingsStorageException($"The settings file '{options.Path}' could not be read.", exception);
        }
    }

    public async Task SaveAsync(AppSettings settings, CancellationToken cancellationToken)
    {
        try
        {
            await ReplaceFileAsync(settings, cancellationToken);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new SettingsStorageException($"The settings file '{options.Path}' could not be saved.", exception);
        }
    }

    private static bool IsValid(AppSettings settings) =>
        settings.BaseTerms.All(term => term is not null)
        && (settings.Mealie is null
            || (settings.Mealie.Url.IsAbsoluteUri
                && (settings.Mealie.Url.Scheme == Uri.UriSchemeHttp || settings.Mealie.Url.Scheme == Uri.UriSchemeHttps)));

    private static FileStreamOptions CreateOwnerOnlyFileOptions()
    {
        var fileOptions = new FileStreamOptions
        {
            Mode = FileMode.CreateNew,
            Access = FileAccess.Write,
            Options = FileOptions.Asynchronous,
        };

        if (!OperatingSystem.IsWindows())
        {
            fileOptions.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        }

        return fileOptions;
    }

    private async Task ReplaceFileAsync(AppSettings settings, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(options.Path)!);
        var temporaryPath = $"{options.Path}.{Guid.NewGuid():N}.tmp";
        var replaced = false;

        try
        {
            await using (var stream = new FileStream(temporaryPath, CreateOwnerOnlyFileOptions()))
            {
                await JsonSerializer.SerializeAsync(stream, settings, SerializerOptions, cancellationToken);
                stream.Flush(flushToDisk: true);
            }

            File.Move(temporaryPath, options.Path, overwrite: true);
            replaced = true;
        }
        finally
        {
            if (!replaced)
            {
                File.Delete(temporaryPath);
            }
        }
    }
}

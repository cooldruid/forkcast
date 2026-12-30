using System.Text.Json;
using System.Text.Json.Serialization;
using Forkcast.Application.Accounts;
using Forkcast.Infrastructure.Files;

namespace Forkcast.Infrastructure.Accounts;

internal sealed class JsonAccountStore(AccountStorageOptions options) : IAccountStore
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    };

    public async Task<IReadOnlyList<Account>> LoadAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using var stream = File.OpenRead(options.Path);
            var file = await JsonSerializer.DeserializeAsync<AccountsFile>(
                stream, SerializerOptions, cancellationToken);

            return file is not null && IsValid(file)
                ? file.Accounts
                : throw new AccountStorageException($"The accounts file '{options.Path}' has invalid values.");
        }
        catch (Exception exception) when (exception is FileNotFoundException or DirectoryNotFoundException)
        {
            return [];
        }
        catch (JsonException exception)
        {
            throw new AccountStorageException(
                $"The accounts file '{options.Path}' is not valid JSON for accounts "
                + $"(line {exception.LineNumber}, byte {exception.BytePositionInLine}).");
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new AccountStorageException($"The accounts file '{options.Path}' could not be read.", exception);
        }
    }

    public async Task SaveAsync(IReadOnlyList<Account> accounts, CancellationToken cancellationToken)
    {
        try
        {
            await OwnerOnlyFile.ReplaceAsync(
                options.Path,
                (stream, token) => JsonSerializer.SerializeAsync(
                    stream, new AccountsFile(accounts), SerializerOptions, token),
                cancellationToken);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new AccountStorageException($"The accounts file '{options.Path}' could not be saved.", exception);
        }
    }

    private static bool IsValid(AccountsFile file) =>
        file.Accounts.Count > 0
        && file.Accounts.All(account => account is not null
            && account.Id != Guid.Empty
            && !string.IsNullOrWhiteSpace(account.UserName)
            && !string.IsNullOrWhiteSpace(account.PasswordHash));
}

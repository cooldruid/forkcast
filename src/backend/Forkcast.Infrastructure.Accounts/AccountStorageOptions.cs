namespace Forkcast.Infrastructure.Accounts;

public sealed record AccountStorageOptions
{
    public string Path { get; init; } = "data/accounts.json";
}

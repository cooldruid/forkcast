namespace Forkcast.Api.Accounts;

public sealed record SessionResponse(bool SetupRequired, string? UserName);

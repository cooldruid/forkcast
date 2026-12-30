using Forkcast.Application.Accounts;

namespace Forkcast.Infrastructure.Accounts;

internal sealed record AccountsFile(IReadOnlyList<Account> Accounts);

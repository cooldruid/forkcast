namespace Forkcast.Application.Accounts;

public sealed record Account(Guid Id, string UserName, string PasswordHash)
{
    public override string ToString() => $"{nameof(Account)} {{ {nameof(Id)} = {Id}, {nameof(UserName)} = {UserName} }}";
}

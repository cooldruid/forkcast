using Forkcast.Application.Accounts;

namespace Forkcast.Application.Tests.Accounts;

internal sealed class FakePasswordHasher : IPasswordHasher
{
    public int Verifications { get; private set; }

    public string Hash(string password) => $"hashed:{new string([.. password.Reverse()])}";

    public bool Verify(string passwordHash, string password)
    {
        Verifications++;
        return passwordHash == Hash(password);
    }
}

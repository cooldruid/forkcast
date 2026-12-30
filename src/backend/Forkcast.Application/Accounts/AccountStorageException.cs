namespace Forkcast.Application.Accounts;

public sealed class AccountStorageException(string message, Exception? innerException = null)
    : Exception(message, innerException);

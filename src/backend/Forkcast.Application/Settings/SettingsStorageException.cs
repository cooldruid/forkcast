namespace Forkcast.Application.Settings;

public sealed class SettingsStorageException(string message, Exception? innerException = null)
    : Exception(message, innerException);

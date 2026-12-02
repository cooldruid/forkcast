namespace Forkcast.Domain;

public sealed class RecipeSearchException(string message, Exception? innerException = null)
    : Exception(message, innerException);

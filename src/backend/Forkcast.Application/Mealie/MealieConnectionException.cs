namespace Forkcast.Application.Mealie;

public sealed class MealieConnectionException(MealieFailure failure, string message, Exception? innerException = null)
    : Exception(message, innerException)
{
    public MealieFailure Failure { get; } = failure;
}

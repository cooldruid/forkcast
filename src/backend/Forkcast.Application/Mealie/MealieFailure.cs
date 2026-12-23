namespace Forkcast.Application.Mealie;

public enum MealieFailure
{
    Unreachable,
    SecureConnectionFailed,
    TokenRejected,
    Redirected,
    NotMealie,
    ImportFailed,
    ImportTimedOut,
    TaggingFailed,
}

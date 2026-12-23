namespace Forkcast.Application.Settings;

public sealed class MealieTokenRequiredException()
    : Exception("A Mealie URL without a saved token was given without a token.");

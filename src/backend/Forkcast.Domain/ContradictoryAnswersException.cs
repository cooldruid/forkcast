namespace Forkcast.Domain;

public sealed class ContradictoryAnswersException(string message) : Exception(message);

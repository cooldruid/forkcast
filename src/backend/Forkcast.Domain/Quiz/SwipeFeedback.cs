namespace Forkcast.Domain.Quiz;

public sealed record SwipeFeedback(IReadOnlyDictionary<string, string> Selections, bool Liked);

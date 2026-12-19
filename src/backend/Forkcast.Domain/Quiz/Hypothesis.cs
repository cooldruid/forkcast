using Forkcast.Domain.Questions;

namespace Forkcast.Domain.Quiz;

public sealed record Hypothesis(IReadOnlyDictionary<string, AnswerOption> Selections, double Prior)
{
    public bool Contains(string questionId, string optionId) =>
        Selections.TryGetValue(questionId, out var option) && option.Id == optionId;
}

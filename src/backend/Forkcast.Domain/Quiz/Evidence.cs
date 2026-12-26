using Forkcast.Domain.Questions;

namespace Forkcast.Domain.Quiz;

public sealed record Evidence
{
    public IReadOnlyList<QuizAnswer> Answers { get; init; } = [];
    public IReadOnlyList<string> PositiveIngredients { get; init; } = [];
    public IReadOnlyList<string> NegativeIngredients { get; init; } = [];
    public IReadOnlyList<SwipeFeedback> Feedback { get; init; } = [];
    public string? Diet { get; init; }

    public Answers ToAnswers(IReadOnlyDictionary<string, AnswerOption> selections) => new()
    {
        Selections = selections.ToDictionary(s => s.Key, string? (s) => s.Value.Id),
        PositiveIngredients = PositiveIngredients,
        NegativeIngredients = NegativeIngredients,
        RejectedOptions = [.. Answers.Where(a => a.Value == AnswerValues.No).Select(a => a.QuestionId)],
    };

    public IReadOnlyList<string> GetWantedIngredients() =>
        ToAnswers(new Dictionary<string, AnswerOption>()).GetWantedIngredients();
}

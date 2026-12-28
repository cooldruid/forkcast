namespace Forkcast.Domain.Questions;

public sealed record Question
{
    public required string Id { get; init; }
    public required int QueryPosition { get; init; }
    public required int DropOrder { get; init; }
    public required IReadOnlyList<AnswerOption> Options { get; init; }
    public IReadOnlyList<OptionGroup> Groups { get; init; } = [];
    public double? AnyPrior { get; init; }
    public bool AlwaysAsk { get; init; }
    public bool MatchIngredients { get; init; }

    public bool IsRelevance => Options.All(o => o.MaxMinutes is null);

    public AnswerOption? GetSelectedOption(Answers answers) =>
        answers.Selections.TryGetValue(Id, out var optionId)
            ? Options.FirstOrDefault(o => o.Id == optionId)
            : null;
}

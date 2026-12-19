namespace Forkcast.Domain.Questions;

public sealed record Question
{
    public required string Id { get; init; }
    public required string Text { get; init; }
    public required int QueryPosition { get; init; }
    public required int DropOrder { get; init; }
    public required IReadOnlyList<AnswerOption> Options { get; init; }
    public double? AnyPrior { get; init; }
    public double Effort { get; init; } = 1;

    public AnswerOption? GetSelectedOption(Answers answers) =>
        answers.Selections.TryGetValue(Id, out var optionId)
            ? Options.FirstOrDefault(o => o.Id == optionId)
            : null;
}

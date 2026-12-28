namespace Forkcast.Domain.Questions;

public sealed record GroupQuestion(Question Dimension, OptionGroup Group, IReadOnlyList<AnswerOption> Options)
{
    public const string TilesText = "Which ones sound good?";

    public string Id => $"{Dimension.Id}/{Group.Id}";

    public string TilesId => $"{Id}/options";

    public string Text => Group.Text ?? $"{Group.Label}?";
}

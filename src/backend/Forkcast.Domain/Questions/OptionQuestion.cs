namespace Forkcast.Domain.Questions;

public sealed record OptionQuestion(Question Dimension, AnswerOption Option)
{
    public string Id => $"{Dimension.Id}:{Option.Id}";

    public string Text => Option.Text ?? $"{Option.Label}?";
}

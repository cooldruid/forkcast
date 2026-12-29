namespace Forkcast.Domain.Questions;

public sealed record OptionGroup
{
    public required string Id { get; init; }
    public required string Label { get; init; }
    public string? Text { get; init; }
    public required IReadOnlyList<AnswerOption> Options { get; init; }
}

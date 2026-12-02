namespace Forkcast.Domain.Questions;

public sealed record AnswerOption
{
    public required string Id { get; init; }
    public required string Label { get; init; }
    public required IReadOnlyList<string> Terms { get; init; }
    public int? MaxMinutes { get; init; }
}

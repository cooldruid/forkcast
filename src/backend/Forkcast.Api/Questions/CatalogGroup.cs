using Forkcast.Domain.Questions;

namespace Forkcast.Api.Questions;

public sealed record CatalogGroup
{
    public required string Label { get; init; }
    public string? Text { get; init; }
    public required IReadOnlyList<AnswerOption> Options { get; init; }
}

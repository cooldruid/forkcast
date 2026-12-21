namespace Forkcast.Domain.Questions;

public sealed record TraitQuestion
{
    public required string Id { get; init; }
    public required string Text { get; init; }
    public required string Trait { get; init; }
    public double Effort { get; init; } = 1;
}

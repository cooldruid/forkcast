namespace Forkcast.Api.Questions;

public sealed record CatalogDimension
{
    public required string Id { get; init; }
    public required int QueryPosition { get; init; }
    public required int DropOrder { get; init; }
    public double? AnyPrior { get; init; }
    public bool AlwaysAsk { get; init; }
    public bool MatchIngredients { get; init; }
}

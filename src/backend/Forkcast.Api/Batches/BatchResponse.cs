using Forkcast.Domain.Batches;
using Forkcast.Domain.Questions;

namespace Forkcast.Api.Batches;

public sealed record BatchResponse(IReadOnlyList<CardResponse> Cards, IReadOnlyList<RandomPick> RandomPicks)
{
    public static BatchResponse From(Batch batch) => new(
        [.. batch.Candidates.Select(CardResponse.From)],
        batch.RandomPicks);
}

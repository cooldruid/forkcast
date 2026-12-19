using Forkcast.Domain.Batches;

namespace Forkcast.Api.Batches;

public sealed record BatchResponse(IReadOnlyList<CardResponse> Cards)
{
    public static BatchResponse From(Batch batch) => new([.. batch.Cards.Select(CardResponse.From)]);
}

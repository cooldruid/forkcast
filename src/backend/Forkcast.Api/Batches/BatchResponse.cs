using System.Text.Json.Serialization;
using Forkcast.Domain.Batches;
using Forkcast.Domain.Diagnostics;

namespace Forkcast.Api.Batches;

public sealed record BatchResponse(
    IReadOnlyList<CardResponse> Cards,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] BatchTrace? Debug = null)
{
    public static BatchResponse From(Batch batch, bool includeDebug) =>
        new([.. batch.Cards.Select(CardResponse.From)], includeDebug ? batch.Trace : null);
}

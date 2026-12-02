using System.Text.Json;
using System.Text.Json.Serialization;

namespace Forkcast.Infrastructure.Search.Web;

internal sealed record SearXngResponse(
    IReadOnlyList<SearXngResult?>? Results,
    [property: JsonPropertyName("unresponsive_engines")] IReadOnlyList<JsonElement>? UnresponsiveEngines);

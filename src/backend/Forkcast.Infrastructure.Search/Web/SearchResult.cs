namespace Forkcast.Infrastructure.Search.Web;

internal sealed record SearchResult(IReadOnlyList<Uri> Urls, IReadOnlyList<string> UnresponsiveEngines);

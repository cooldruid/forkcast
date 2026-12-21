namespace Forkcast.Api.Batches;

public sealed record FeedbackRequest(Dictionary<string, string?>? Selections, bool Liked);

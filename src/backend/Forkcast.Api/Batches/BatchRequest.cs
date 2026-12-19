using Forkcast.Api.Quiz;
using Forkcast.Domain.Quiz;

namespace Forkcast.Api.Batches;

public sealed record BatchRequest : QuizRequest
{
    public const int MaxFeedback = 500;
    public const int MaxSeenUrls = 1000;
    public const int MaxRound = 10_000;

    public List<FeedbackRequest?>? Feedback { get; init; }
    public List<string?>? SeenUrls { get; init; }
    public int Seed { get; init; }
    public int Round { get; init; }

    public override Dictionary<string, string[]> GetErrors()
    {
        var errors = base.GetErrors();

        if (Feedback?.Count > MaxFeedback)
        {
            errors["feedback"] = [$"At most {MaxFeedback} feedback items are allowed."];
        }
        else if (Feedback?.Any(f => f?.Selections is not { } selections || !AreValidSelections(selections)) == true)
        {
            errors["feedback"] = [$"Every feedback item needs at most {MaxAnswers} selections with ids of at most {MaxIdLength} characters."];
        }

        if (SeenUrls?.Count > MaxSeenUrls)
        {
            errors["seenUrls"] = [$"At most {MaxSeenUrls} URLs are allowed."];
        }
        else if (SeenUrls?.Any(u => !IsHttpUrl(u)) == true)
        {
            errors["seenUrls"] = ["Every URL must be an absolute http(s) URL."];
        }

        if (Round is < 0 or > MaxRound)
        {
            errors["round"] = [$"The round must be between 0 and {MaxRound}."];
        }

        return errors;
    }

    public override Evidence ToEvidence() => base.ToEvidence() with
    {
        Feedback = [.. (Feedback ?? []).OfType<FeedbackRequest>().Select(f => new SwipeFeedback(
            f.Selections!.ToDictionary(s => s.Key, s => s.Value!),
            f.Liked))],
    };

    public IReadOnlyList<Uri> ToSeenUrls() => [.. (SeenUrls ?? []).OfType<string>().Select(u => new Uri(u))];

    private static bool AreValidSelections(Dictionary<string, string?> selections) =>
        selections.Count <= MaxAnswers && selections.All(s => IsId(s.Key) && IsId(s.Value));

    private static bool IsHttpUrl(string? value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var url)
        && (url.Scheme == Uri.UriSchemeHttp || url.Scheme == Uri.UriSchemeHttps);
}

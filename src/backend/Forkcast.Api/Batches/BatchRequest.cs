using Forkcast.Domain;

namespace Forkcast.Api.Batches;

public sealed record BatchRequest
{
    public const int MaxSelections = 50;
    public const int MaxIngredients = 20;
    public const int MaxIngredientLength = 50;
    public const int MaxSeenUrls = 1000;

    public Dictionary<string, string?>? Selections { get; init; }
    public List<string?>? PositiveIngredients { get; init; }
    public List<string?>? NegativeIngredients { get; init; }
    public List<string?>? SeenUrls { get; init; }

    public Dictionary<string, string[]> GetErrors()
    {
        var errors = new Dictionary<string, string[]>();

        if (Selections?.Count > MaxSelections)
        {
            errors["selections"] = [$"At most {MaxSelections} selections are allowed."];
        }

        AddIngredientErrors(errors, "positiveIngredients", PositiveIngredients);
        AddIngredientErrors(errors, "negativeIngredients", NegativeIngredients);

        if (SeenUrls?.Count > MaxSeenUrls)
        {
            errors["seenUrls"] = [$"At most {MaxSeenUrls} URLs are allowed."];
        }
        else if (SeenUrls?.Any(u => !IsHttpUrl(u)) == true)
        {
            errors["seenUrls"] = ["Every URL must be an absolute http(s) URL."];
        }

        return errors;
    }

    public Answers ToAnswers() => new()
    {
        Selections = Selections ?? [],
        PositiveIngredients = [.. (PositiveIngredients ?? []).OfType<string>()],
        NegativeIngredients = [.. (NegativeIngredients ?? []).OfType<string>()],
    };

    public IReadOnlyList<Uri> ToSeenUrls() => [.. (SeenUrls ?? []).OfType<string>().Select(u => new Uri(u))];

    private static void AddIngredientErrors(
        Dictionary<string, string[]> errors, string name, List<string?>? ingredients)
    {
        if (ingredients?.Count > MaxIngredients)
        {
            errors[name] = [$"At most {MaxIngredients} ingredients are allowed."];
        }
        else if (ingredients?.Any(i => i is null || i.Length > MaxIngredientLength) == true)
        {
            errors[name] = [$"Every ingredient must be a text of at most {MaxIngredientLength} characters."];
        }
    }

    private static bool IsHttpUrl(string? value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var url)
        && (url.Scheme == Uri.UriSchemeHttp || url.Scheme == Uri.UriSchemeHttps);
}

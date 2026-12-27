using Forkcast.Application.Settings;
using Forkcast.Domain;

namespace Forkcast.Api.Settings;

public sealed record SettingsRequest
{
    public const int MaxBaseTerms = 10;
    public const int MaxBaseTermLength = 50;

    public required List<string?>? BaseTerms { get; init; }
    public required string? Diet { get; init; }
    public required MealieRequest? Mealie { get; init; }

    public Dictionary<string, string[]> GetErrors()
    {
        var errors = new Dictionary<string, string[]>();

        if (BaseTerms is null)
        {
            errors["baseTerms"] = ["The list of base search terms is missing."];
        }
        else if (BaseTerms.Count > MaxBaseTerms)
        {
            errors["baseTerms"] = [$"At most {MaxBaseTerms} base search terms are allowed."];
        }
        else if (BaseTerms.Any(string.IsNullOrWhiteSpace))
        {
            errors["baseTerms"] = ["Base search terms must not be blank."];
        }
        else if (BaseTerms.Any(t => t!.Trim().Length > MaxBaseTermLength))
        {
            errors["baseTerms"] = [$"Every base search term can be at most {MaxBaseTermLength} characters."];
        }

        if (Diet is not null && !Diets.All.Contains(Diet))
        {
            errors["diet"] = [$"The diet must be one of: {string.Join(", ", Diets.All)}."];
        }

        Mealie?.AddErrors(errors);

        return errors;
    }

    public SettingsUpdate ToUpdate() => new()
    {
        BaseTerms = [.. (BaseTerms ?? []).OfType<string>()],
        Diet = Diet,
        Mealie = Mealie?.ToUpdate(),
    };
}

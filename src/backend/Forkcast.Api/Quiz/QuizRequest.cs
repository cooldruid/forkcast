using Forkcast.Domain.Quiz;

namespace Forkcast.Api.Quiz;

public record QuizRequest
{
    public const int MaxAnswers = 50;
    public const int MaxIdLength = 100;
    public const int MaxIngredients = 20;
    public const int MaxIngredientLength = 50;

    public List<QuizAnswerRequest?>? Answers { get; init; }
    public List<string?>? PositiveIngredients { get; init; }
    public List<string?>? NegativeIngredients { get; init; }
    public int? Seed { get; init; }

    public virtual Dictionary<string, string[]> GetErrors()
    {
        var errors = new Dictionary<string, string[]>();

        if (Answers?.Count > MaxAnswers)
        {
            errors["answers"] = [$"At most {MaxAnswers} answers are allowed."];
        }
        else if (Answers?.Any(a => !IsId(a?.QuestionId) || !IsId(a?.Value)) == true)
        {
            errors["answers"] = [$"Every answer needs a questionId and a value of at most {MaxIdLength} characters."];
        }

        AddIngredientErrors(errors, "positiveIngredients", PositiveIngredients);
        AddIngredientErrors(errors, "negativeIngredients", NegativeIngredients);

        return errors;
    }

    public virtual Evidence ToEvidence() => new()
    {
        Answers = [.. (Answers ?? []).OfType<QuizAnswerRequest>().Select(a => new QuizAnswer(a.QuestionId!, a.Value!))],
        PositiveIngredients = [.. (PositiveIngredients ?? []).OfType<string>()],
        NegativeIngredients = [.. (NegativeIngredients ?? []).OfType<string>()],
    };

    protected static bool IsId(string? value) => value is { Length: > 0 and <= MaxIdLength };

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
}

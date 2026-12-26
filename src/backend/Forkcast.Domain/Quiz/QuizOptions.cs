namespace Forkcast.Domain.Quiz;

public sealed record QuizOptions
{
    public int MaxQuestions { get; init; } = 40;
    public int MaxTraitQuestions { get; init; } = 3;
    public int QuestionsAfterYes { get; init; } = 5;
    public int ShortlistSize { get; init; } = 3;
    public int MaxShortlistSize { get; init; } = 6;
    public int MaxQueriesPerOption { get; init; } = 3;
    public int LikedQueries { get; init; } = 3;
    public double MinGain { get; init; } = 0.05;
    public double AnswerNoise { get; init; } = 0.1;
    public double OptionYesBoost { get; init; } = 3;
    public double OptionNoNoise { get; init; } = 0;
    public double QuestionSpread { get; init; } = 0.7;
    public int MinTerms { get; init; } = 2;
    public int QueriesPerBatch { get; init; } = 6;
    public double PlanSharpness { get; init; } = 1;
    public double IngredientBoost { get; init; } = 3;
    public double LikeFactor { get; init; } = 1.5;
    public double SkipFactor { get; init; } = 0.85;

    public IReadOnlyList<string> GetErrors()
    {
        var errors = new List<string>();

        AddIfNotPositive(errors, nameof(MaxQuestions), MaxQuestions);
        AddIfNotPositive(errors, nameof(MaxTraitQuestions), MaxTraitQuestions);
        AddIfNotPositive(errors, nameof(QuestionsAfterYes), QuestionsAfterYes);
        AddIfNotPositive(errors, nameof(ShortlistSize), ShortlistSize);
        AddIfNotPositive(errors, nameof(MaxShortlistSize), MaxShortlistSize);
        AddIfNotPositive(errors, nameof(QueriesPerBatch), QueriesPerBatch);
        AddIfNotPositive(errors, nameof(MaxQueriesPerOption), MaxQueriesPerOption);
        AddIfNotPositive(errors, nameof(OptionYesBoost), OptionYesBoost);
        AddIfNotPositive(errors, nameof(IngredientBoost), IngredientBoost);
        AddIfNotPositive(errors, nameof(LikeFactor), LikeFactor);
        AddIfNotPositive(errors, nameof(SkipFactor), SkipFactor);

        if (PlanSharpness is <= 0 or > 1)
        {
            errors.Add($"{nameof(PlanSharpness)} must be in (0, 1].");
        }

        if (MinTerms < 0)
        {
            errors.Add($"{nameof(MinTerms)} must not be negative.");
        }

        if (LikedQueries < 0)
        {
            errors.Add($"{nameof(LikedQueries)} must not be negative.");
        }

        if (MinGain < 0)
        {
            errors.Add($"{nameof(MinGain)} must not be negative.");
        }

        AddIfNotNoise(errors, nameof(AnswerNoise), AnswerNoise);
        AddIfNotNoise(errors, nameof(OptionNoNoise), OptionNoNoise);

        if (QuestionSpread is < 0 or >= 1)
        {
            errors.Add($"{nameof(QuestionSpread)} must be in [0, 1).");
        }

        return errors;
    }

    public double GetTraitYesProbability(double traitValue) =>
        AnswerNoise + (1 - 2 * AnswerNoise) * traitValue;

    private static void AddIfNotNoise(List<string> errors, string name, double value)
    {
        if (value is < 0 or >= 0.5)
        {
            errors.Add($"{name} must be in [0, 0.5).");
        }
    }

    private static void AddIfNotPositive(List<string> errors, string name, double value)
    {
        if (value <= 0)
        {
            errors.Add($"{name} must be positive.");
        }
    }
}

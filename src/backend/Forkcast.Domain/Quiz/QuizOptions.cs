namespace Forkcast.Domain.Quiz;

public sealed record QuizOptions
{
    public int MaxQuestions { get; init; } = 16;
    public int MaxQuestionsPerTopic { get; init; } = 6;
    public int MaxTraitQuestions { get; init; } = 3;
    public int MaxQuestionsPerDimension { get; init; } = 5;
    public int ShortlistSize { get; init; } = 3;
    public double SettledMass { get; init; } = 0.7;
    public double MinGain { get; init; } = 0.05;
    public double StopMass { get; init; } = 0.6;
    public double AnswerNoise { get; init; } = 0.1;
    public double OptionYesNoise { get; init; } = 0.1;
    public double OptionNoNoise { get; init; } = 0;
    public double QuestionSpread { get; init; } = 0.7;
    public double RepeatEffort { get; init; } = 2;
    public int ConfidentQueries { get; init; } = 4;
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
        AddIfNotPositive(errors, nameof(MaxQuestionsPerTopic), MaxQuestionsPerTopic);
        AddIfNotPositive(errors, nameof(MaxTraitQuestions), MaxTraitQuestions);
        AddIfNotPositive(errors, nameof(MaxQuestionsPerDimension), MaxQuestionsPerDimension);
        AddIfNotPositive(errors, nameof(ShortlistSize), ShortlistSize);
        AddIfNotPositive(errors, nameof(ConfidentQueries), ConfidentQueries);
        AddIfNotPositive(errors, nameof(QueriesPerBatch), QueriesPerBatch);
        AddIfNotPositive(errors, nameof(IngredientBoost), IngredientBoost);
        AddIfNotPositive(errors, nameof(LikeFactor), LikeFactor);
        AddIfNotPositive(errors, nameof(SkipFactor), SkipFactor);

        if (RepeatEffort < 1)
        {
            errors.Add($"{nameof(RepeatEffort)} must be at least 1.");
        }

        if (PlanSharpness is <= 0 or > 1)
        {
            errors.Add($"{nameof(PlanSharpness)} must be in (0, 1].");
        }

        if (MinTerms < 0)
        {
            errors.Add($"{nameof(MinTerms)} must not be negative.");
        }

        if (MinGain < 0)
        {
            errors.Add($"{nameof(MinGain)} must not be negative.");
        }

        if (StopMass is <= 0 or > 1)
        {
            errors.Add($"{nameof(StopMass)} must be in (0, 1].");
        }

        if (SettledMass is <= 0 or > 1)
        {
            errors.Add($"{nameof(SettledMass)} must be in (0, 1].");
        }

        AddIfNotNoise(errors, nameof(AnswerNoise), AnswerNoise);
        AddIfNotNoise(errors, nameof(OptionYesNoise), OptionYesNoise);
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

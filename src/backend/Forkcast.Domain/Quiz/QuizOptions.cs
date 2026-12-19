namespace Forkcast.Domain.Quiz;

public sealed record QuizOptions
{
    public int MaxQuestions { get; init; } = 4;
    public double MinGain { get; init; } = 0.1;
    public double StopMass { get; init; } = 0.5;
    public double AnswerNoise { get; init; } = 0.1;
    public int MaxDirectOptions { get; init; } = 4;
    public double MinOptionProbability { get; init; } = 0.05;
    public int MinTerms { get; init; } = 2;
    public int QueriesPerBatch { get; init; } = 6;
    public double IngredientBoost { get; init; } = 3;
    public double LikeFactor { get; init; } = 1.5;
    public double SkipFactor { get; init; } = 0.85;

    public IReadOnlyList<string> GetErrors()
    {
        var errors = new List<string>();

        AddIfNotPositive(errors, nameof(MaxQuestions), MaxQuestions);
        AddIfNotPositive(errors, nameof(MaxDirectOptions), MaxDirectOptions);
        AddIfNotPositive(errors, nameof(QueriesPerBatch), QueriesPerBatch);
        AddIfNotPositive(errors, nameof(IngredientBoost), IngredientBoost);
        AddIfNotPositive(errors, nameof(LikeFactor), LikeFactor);
        AddIfNotPositive(errors, nameof(SkipFactor), SkipFactor);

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

        if (MinOptionProbability is < 0 or > 1)
        {
            errors.Add($"{nameof(MinOptionProbability)} must be in [0, 1].");
        }

        if (AnswerNoise is < 0 or >= 0.5)
        {
            errors.Add($"{nameof(AnswerNoise)} must be in [0, 0.5).");
        }

        return errors;
    }

    private static void AddIfNotPositive(List<string> errors, string name, double value)
    {
        if (value <= 0)
        {
            errors.Add($"{name} must be positive.");
        }
    }
}

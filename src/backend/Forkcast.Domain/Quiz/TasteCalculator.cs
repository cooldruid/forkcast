using Forkcast.Domain.Questions;

namespace Forkcast.Domain.Quiz;

public sealed class TasteCalculator(QuestionCatalog catalog, QuizOptions options)
{
    private const double NoOpinion = 0.5;

    public TasteBelief Calculate(Evidence evidence)
    {
        ArgumentNullException.ThrowIfNull(evidence);

        var wanted = evidence.GetWantedIngredients();
        var unwanted = new AvoidedIngredients(
            catalog, TextNormalizer.NormalizeAll(evidence.NegativeIngredients), wanted);
        var answers = AnswerExpander.Expand(catalog, evidence.Answers);
        var dimensions = new Dictionary<string, DimensionBelief>();

        foreach (var question in catalog.Questions)
        {
            dimensions[question.Id] = CalculateDimension(question, evidence, answers, unwanted, wanted);
        }

        return new TasteBelief(dimensions);
    }

    private DimensionBelief CalculateDimension(
        Question question,
        Evidence evidence,
        IReadOnlyList<QuizAnswer> answers,
        AvoidedIngredients unwanted,
        IReadOnlyList<string> wanted)
    {
        var values = GetValues(question);
        var weights = values.Select(v => v?.Prior ?? question.AnyPrior ?? 0).ToArray();

        for (var i = 0; i < weights.Length; i++)
        {
            if (values[i] is not { } option)
            {
                continue;
            }

            if (unwanted.Excludes(option) || (evidence.Diet is { } diet && option.NotFor.Contains(diet)))
            {
                weights[i] = 0;
            }
            else if (option.MatchesAny(wanted))
            {
                weights[i] *= options.IngredientBoost;
            }
        }

        foreach (var answer in answers)
        {
            ApplyOptionAnswer(question, values, weights, answer);
        }

        foreach (var feedback in evidence.Feedback)
        {
            ApplyFeedback(question, values, weights, feedback);
        }

        var baseWeights = (double[])weights.Clone();

        foreach (var answer in evidence.Answers)
        {
            ApplyTraitAnswer(values, weights, answer);
        }

        if (weights.Sum() <= 0)
        {
            throw new ContradictoryAnswersException(
                $"The evidence leaves no option of '{question.Id}' with a positive weight.");
        }

        return new DimensionBelief(question, values, weights, baseWeights);
    }

    private void ApplyTraitAnswer(IReadOnlyList<AnswerOption?> values, double[] weights, QuizAnswer answer)
    {
        if (catalog.TraitQuestions.FirstOrDefault(q => q.Id == answer.QuestionId) is not { } question
            || answer.Value is not (AnswerValues.Yes or AnswerValues.No))
        {
            return;
        }

        for (var i = 0; i < weights.Length; i++)
        {
            var yes = GetTraitYesProbability(values[i], question.Trait);
            weights[i] *= answer.Value == AnswerValues.Yes ? yes : 1 - yes;
        }
    }

    public double GetTraitYesProbability(AnswerOption? option, string trait)
    {
        var traitValue = option is not null && option.Traits.TryGetValue(trait, out var own) ? own : NoOpinion;

        return options.GetTraitYesProbability(traitValue);
    }

    private void ApplyOptionAnswer(
        Question dimension,
        IReadOnlyList<AnswerOption?> values,
        double[] weights,
        QuizAnswer answer)
    {
        if (answer.Value is not (AnswerValues.Yes or AnswerValues.No)
            || catalog.GetOptionQuestions().FirstOrDefault(q => q.Id == answer.QuestionId) is not { } question
            || question.Dimension.Id != dimension.Id)
        {
            return;
        }

        var isYes = answer.Value == AnswerValues.Yes;
        var isFilter = dimension.Options.Any(o => o.MaxMinutes is not null);

        for (var i = 0; i < weights.Length; i++)
        {
            var isAnswered = values[i]?.Id == question.Option.Id;
            weights[i] *= (isFilter, isYes) switch
            {
                (false, true) => isAnswered ? options.OptionYesBoost : 1,
                (false, false) => isAnswered ? options.OptionNoNoise : 1 - options.OptionNoNoise,
                _ => isAnswered == isYes ? 1 : 0,
            };
        }
    }

    private void ApplyFeedback(
        Question dimension,
        IReadOnlyList<AnswerOption?> values,
        double[] weights,
        SwipeFeedback feedback)
    {
        var factor = feedback.Liked ? options.LikeFactor : options.SkipFactor;

        if (!feedback.Selections.TryGetValue(dimension.Id, out var optionId))
        {
            return;
        }

        for (var i = 0; i < weights.Length; i++)
        {
            if (values[i]?.Id == optionId)
            {
                weights[i] *= factor;
            }
        }
    }

    private static IReadOnlyList<AnswerOption?> GetValues(Question question)
    {
        var values = new List<AnswerOption?>(question.Options);

        if (question.AnyPrior is not null)
        {
            values.Add(null);
        }

        return values;
    }
}

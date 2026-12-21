using Forkcast.Domain.Questions;

namespace Forkcast.Domain.Quiz;

public sealed class BeliefCalculator(QuestionCatalog catalog, HypothesisSpace space, QuizOptions options)
{
    public Belief Calculate(Evidence evidence)
    {
        ArgumentNullException.ThrowIfNull(evidence);

        var hypotheses = space.Hypotheses;
        var weights = hypotheses.Select(h => h.Prior).ToArray();

        var unwanted = TextNormalizer.NormalizeAll(evidence.NegativeIngredients);
        Scale(weights, h => h.Selections.Values.Any(o => o.MatchesAny(unwanted)), 0);

        var wanted = evidence.GetWantedIngredients();
        Scale(weights, h => h.Selections.Values.Any(o => o.MatchesAny(wanted)), options.IngredientBoost);

        foreach (var answer in evidence.Answers)
        {
            ApplyTraitAnswer(weights, answer);
        }

        foreach (var answer in evidence.Answers)
        {
            ApplyOptionAnswer(weights, answer);
        }

        foreach (var feedback in evidence.Feedback)
        {
            ApplyFeedback(weights, feedback);
        }

        if (weights.Sum() <= 0)
        {
            throw new ContradictoryAnswersException("The evidence leaves no hypothesis with a positive weight.");
        }

        return new Belief(hypotheses, weights);
    }

    public IReadOnlyList<double> GetYesProbabilities(string trait) =>
        [.. space.GetTraitValues(trait).Select(t => options.AnswerNoise + (1 - 2 * options.AnswerNoise) * t)];

    public IReadOnlyList<double> GetOptionAnswerFactors(OptionQuestion question, bool isYes)
    {
        ArgumentNullException.ThrowIfNull(question);

        var isFilter = question.Dimension.Options.Any(o => o.MaxMinutes is not null);
        var noise = isFilter ? 0 : isYes ? options.OptionYesNoise : options.OptionNoNoise;

        return [.. space.Hypotheses.Select(h =>
            h.Contains(question.Dimension.Id, question.Option.Id) == isYes ? 1 - noise : noise)];
    }

    private void ApplyTraitAnswer(double[] weights, QuizAnswer answer)
    {
        if (catalog.TraitQuestions.FirstOrDefault(q => q.Id == answer.QuestionId) is not { } question
            || answer.Value is not (AnswerValues.Yes or AnswerValues.No))
        {
            return;
        }

        var yes = GetYesProbabilities(question.Trait);
        for (var i = 0; i < weights.Length; i++)
        {
            weights[i] *= answer.Value == AnswerValues.Yes ? yes[i] : 1 - yes[i];
        }
    }

    private void ApplyOptionAnswer(double[] weights, QuizAnswer answer)
    {
        if (catalog.GetOptionQuestions().FirstOrDefault(q => q.Id == answer.QuestionId) is not { } question
            || answer.Value is not (AnswerValues.Yes or AnswerValues.No))
        {
            return;
        }

        var factors = GetOptionAnswerFactors(question, answer.Value == AnswerValues.Yes);
        for (var i = 0; i < weights.Length; i++)
        {
            weights[i] *= factors[i];
        }
    }

    private void ApplyFeedback(double[] weights, SwipeFeedback feedback)
    {
        var factor = feedback.Liked ? options.LikeFactor : options.SkipFactor;

        foreach (var (questionId, optionId) in feedback.Selections)
        {
            var isKnown = catalog.Questions.Any(q => q.Id == questionId && q.Options.Any(o => o.Id == optionId));
            if (isKnown)
            {
                Scale(weights, h => h.Contains(questionId, optionId), factor);
            }
        }
    }

    private void Scale(double[] weights, Func<Hypothesis, bool> predicate, double factor)
    {
        for (var i = 0; i < weights.Length; i++)
        {
            if (predicate(space.Hypotheses[i]))
            {
                weights[i] *= factor;
            }
        }
    }
}

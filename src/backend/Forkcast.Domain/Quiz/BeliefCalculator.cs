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
            ApplyDirectAnswer(weights, answer);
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

    public double GetYesProbability(double traitValue) =>
        options.AnswerNoise + (1 - 2 * options.AnswerNoise) * traitValue;

    private void ApplyTraitAnswer(double[] weights, QuizAnswer answer)
    {
        if (catalog.TraitQuestions.FirstOrDefault(q => q.Id == answer.QuestionId) is not { } question
            || answer.Value is not (AnswerValues.Yes or AnswerValues.No))
        {
            return;
        }

        var traitValues = space.GetTraitValues(question.Trait);
        for (var i = 0; i < weights.Length; i++)
        {
            var yes = GetYesProbability(traitValues[i]);
            weights[i] *= answer.Value == AnswerValues.Yes ? yes : 1 - yes;
        }
    }

    private void ApplyDirectAnswer(double[] weights, QuizAnswer answer)
    {
        if (catalog.Questions.FirstOrDefault(q => q.Id == answer.QuestionId) is not { } question)
        {
            return;
        }

        if (question.Options.Any(o => o.Id == answer.Value))
        {
            Scale(weights, h => !h.Contains(question.Id, answer.Value), 0);
        }
        else if (question.Options is [var single] && answer.Value is AnswerValues.Yes or AnswerValues.No)
        {
            var keep = answer.Value == AnswerValues.Yes;
            Scale(weights, h => h.Contains(question.Id, single.Id) != keep, 0);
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

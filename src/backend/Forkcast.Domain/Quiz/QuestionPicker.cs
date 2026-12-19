using Forkcast.Domain.Questions;

namespace Forkcast.Domain.Quiz;

public sealed class QuestionPicker(QuestionCatalog catalog, BeliefCalculator calculator, QuizOptions options)
{
    public QuizStep Next(Evidence evidence)
    {
        ArgumentNullException.ThrowIfNull(evidence);

        var belief = calculator.Calculate(evidence);
        var optionQuestions = catalog.GetOptionQuestions().ToList();
        var answered = evidence.Answers.Select(a => a.QuestionId).ToHashSet();
        var answerCount = optionQuestions.Count(q => answered.Contains(q.Id))
            + catalog.TraitQuestions.Count(q => answered.Contains(q.Id));

        var topMass = belief.TopMass(options.QueriesPerBatch);
        var progress = Math.Min(1, Math.Max((double)answerCount / options.MaxQuestions, topMass / options.StopMass));

        if (answerCount >= options.MaxQuestions || topMass >= options.StopMass)
        {
            return new QuizStep(null, progress);
        }

        var entropy = belief.Entropy();
        var candidates = optionQuestions
            .Where(q => !answered.Contains(q.Id))
            .Select(q => ScoreOptionQuestion(belief, entropy, q))
            .Concat(catalog.TraitQuestions
                .Where(q => !answered.Contains(q.Id))
                .Select(q => ScoreTraitQuestion(belief, entropy, q)));

        ScoredQuestion? best = null;
        foreach (var candidate in candidates.Where(c => c.Gain >= options.MinGain))
        {
            if (best is null || candidate.Score > best.Score)
            {
                best = candidate;
            }
        }

        return new QuizStep(best?.Question, progress);
    }

    private static ScoredQuestion ScoreOptionQuestion(Belief belief, double entropy, OptionQuestion question)
    {
        var outcomes = new[] { true, false }.Select(isYes => belief.Weights.Select((w, i) =>
            belief.Hypotheses[i].Contains(question.Dimension.Id, question.Option.Id) == isYes ? w : 0));

        return new ScoredQuestion(
            new AskedQuestion(question.Id, question.Text),
            GetGain(entropy, outcomes),
            question.Dimension.Effort);
    }

    private ScoredQuestion ScoreTraitQuestion(Belief belief, double entropy, TraitQuestion question)
    {
        var yes = calculator.GetYesProbabilities(question.Trait);
        var outcomes = new[] { true, false }.Select(isYes =>
            belief.Weights.Select((w, i) => w * (isYes ? yes[i] : 1 - yes[i])));

        return new ScoredQuestion(
            new AskedQuestion(question.Id, question.Text),
            GetGain(entropy, outcomes),
            question.Effort);
    }

    private static double GetGain(double entropy, IEnumerable<IEnumerable<double>> outcomes)
    {
        var posteriors = outcomes.Select(o => o.ToList()).ToList();
        var masses = posteriors.Select(p => p.Sum()).ToList();
        var total = masses.Sum();

        var expected = posteriors
            .Zip(masses)
            .Where(p => p.Second > 0)
            .Sum(p => p.Second / total * Belief.EntropyOf(p.First));

        return entropy - expected;
    }
}

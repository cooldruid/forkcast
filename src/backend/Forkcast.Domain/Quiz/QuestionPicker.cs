using Forkcast.Domain.Diagnostics;
using Forkcast.Domain.Questions;

namespace Forkcast.Domain.Quiz;

public sealed class QuestionPicker(QuestionCatalog catalog, BeliefCalculator calculator, QuizOptions options)
{
    private const double Tolerance = 1e-9;
    private const int SeedMultiplier = 1_000_003;

    public QuizStep Next(Evidence evidence, int? seed = null)
    {
        ArgumentNullException.ThrowIfNull(evidence);

        var belief = calculator.Calculate(evidence);
        var optionQuestions = catalog.GetOptionQuestions().ToList();
        var answered = evidence.Answers.Select(a => a.QuestionId).ToHashSet();
        var answerCount = optionQuestions.Count(q => answered.Contains(q.Id))
            + catalog.TraitQuestions.Count(q => answered.Contains(q.Id));

        var confidence = belief.Confidence(options.ConfidentQueries, options.StopMass);
        var progress = Math.Min(1, Math.Max((double)answerCount / options.MaxQuestions, confidence / options.StopMass));

        var current = new Outlook(belief.Entropy(), confidence, options.ConfidentQueries, options.StopMass);
        var scored = optionQuestions
            .Where(q => !answered.Contains(q.Id))
            .Select(q => ScoreOptionQuestion(belief, current, q))
            .Concat(catalog.TraitQuestions
                .Where(q => !answered.Contains(q.Id))
                .Select(q => ScoreTraitQuestion(belief, current, q)))
            .ToList();

        ScoredQuestion? best = null;
        foreach (var candidate in scored.Where(c => c.Gain >= options.MinGain))
        {
            if (best is null
                || candidate.Score > best.Score + Tolerance
                || (candidate.Score > best.Score - Tolerance && candidate.GainScore > best.GainScore + Tolerance))
            {
                best = candidate;
            }
        }

        var pool = GetPool(scored, best);
        var chosen = seed is { } value && pool.Count > 1
            ? PickWeighted(pool, new Random(unchecked(value * SeedMultiplier + answerCount)))
            : best;

        var stopReason = answerCount >= options.MaxQuestions ? StopReasons.MaxQuestions
            : confidence >= options.StopMass - Tolerance ? StopReasons.Confident
            : best is null ? StopReasons.NoInformativeQuestion
            : null;

        return new QuizStep(stopReason is null ? chosen!.Question : null, progress)
        {
            Trace = new QuizTrace(
                answerCount,
                options.MaxQuestions,
                options.StopMass,
                options.MinGain,
                stopReason,
                BeliefTrace.From(belief, catalog, options.ConfidentQueries, options.StopMass),
                [.. scored
                    .OrderByDescending(q => q == chosen)
                    .ThenByDescending(pool.Contains)
                    .ThenByDescending(q => q.Gain >= options.MinGain)
                    .ThenByDescending(q => q.Score)
                    .ThenByDescending(q => q.GainScore)
                    .Select(q => new QuestionTrace(
                        q.Question.Id,
                        q.Question.Text,
                        q.ConfidenceGain,
                        q.Gain,
                        q.Effort,
                        q.Score,
                        q.Gain >= options.MinGain,
                        pool.Contains(q)))]),
        };
    }

    private ScoredQuestion ScoreOptionQuestion(Belief belief, Outlook current, OptionQuestion question)
    {
        var outcomes = new[] { true, false }.Select(isYes =>
        {
            var factors = calculator.GetOptionAnswerFactors(question, isYes);
            return belief.Weights.Select((w, i) => w * factors[i]);
        });

        return Score(belief, current, new AskedQuestion(question.Id, question.Text), outcomes, question.Dimension.Effort);
    }

    private ScoredQuestion ScoreTraitQuestion(Belief belief, Outlook current, TraitQuestion question)
    {
        var yes = calculator.GetYesProbabilities(question.Trait);
        var outcomes = new[] { true, false }.Select(isYes =>
            belief.Weights.Select((w, i) => w * (isYes ? yes[i] : 1 - yes[i])));

        return Score(belief, current, new AskedQuestion(question.Id, question.Text), outcomes, question.Effort);
    }

    private List<ScoredQuestion> GetPool(List<ScoredQuestion> scored, ScoredQuestion? best)
    {
        if (best is null)
        {
            return [];
        }

        var byConfidence = best.Score > Tolerance;
        var threshold = Key(best) * (1 - options.QuestionSpread) - Tolerance;

        return [.. scored.Where(q => q.Gain >= options.MinGain && Key(q) >= threshold)];

        double Key(ScoredQuestion question) => byConfidence ? question.Score : question.GainScore;
    }

    private static ScoredQuestion PickWeighted(List<ScoredQuestion> pool, Random random)
    {
        var byConfidence = pool.Max(q => q.Score) > Tolerance;
        var keys = pool.Select(q => Math.Max(byConfidence ? q.Score : q.GainScore, Tolerance)).ToList();
        var target = random.NextDouble() * keys.Sum();

        for (var i = 0; i < pool.Count; i++)
        {
            target -= keys[i];
            if (target < 0)
            {
                return pool[i];
            }
        }

        return pool[^1];
    }

    private static ScoredQuestion Score(
        Belief belief,
        Outlook current,
        AskedQuestion question,
        IEnumerable<IEnumerable<double>> outcomes,
        double effort)
    {
        var posteriors = outcomes.Select(o => o.ToList()).ToList();
        var masses = posteriors.Select(p => p.Sum()).ToList();
        var total = masses.Sum();

        var expectedEntropy = 0.0;
        var expectedConfidence = 0.0;
        foreach (var (posterior, mass) in posteriors.Zip(masses).Where(p => p.Second > 0))
        {
            expectedEntropy += mass / total * Belief.EntropyOf(posterior);
            expectedConfidence += mass / total
                * new Belief(belief.Hypotheses, posterior).Confidence(current.ConfidentQueries, current.StopMass);
        }

        return new ScoredQuestion(
            question,
            current.Entropy - expectedEntropy,
            expectedConfidence - current.Confidence,
            effort);
    }
}

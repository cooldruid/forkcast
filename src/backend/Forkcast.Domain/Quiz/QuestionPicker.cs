using Forkcast.Domain.Diagnostics;
using Forkcast.Domain.Questions;

namespace Forkcast.Domain.Quiz;

public sealed class QuestionPicker(
    QuestionCatalog catalog,
    TasteCalculator calculator,
    QuizStatusCalculator statusCalculator,
    QuizOptions options)
{
    private const double Tolerance = 1e-9;
    private const int SeedMultiplier = 1_000_003;
    private const double MaxUnfinishedProgress = 0.95;

    public QuizStep Next(Evidence evidence, int? seed = null)
    {
        ArgumentNullException.ThrowIfNull(evidence);

        var belief = calculator.Calculate(evidence);
        var status = statusCalculator.Calculate(evidence, belief);
        var random = seed is { } value ? new Random(unchecked(value * SeedMultiplier + status.AnswerCount)) : null;
        var decision = Decide(evidence, belief, status, random);

        return new QuizStep(decision.Chosen?.Question, GetProgress(status, decision.Chosen is null))
        {
            Trace = new QuizTrace(
                status.AnswerCount,
                options.MaxQuestions,
                status.TraitCount,
                options.MaxTraitQuestions,
                options.QuestionsAfterYes,
                options.MinGain,
                decision.StopReason,
                decision.Kind,
                decision.Dimension,
                BeliefTrace.From(belief, status),
                [.. decision.Candidates
                    .OrderByDescending(c => c == decision.Chosen)
                    .ThenByDescending(decision.Pool.Contains)
                    .ThenByDescending(c => c.IsEligible)
                    .ThenByDescending(c => c.Score)
                    .Select(c => new QuestionTrace(
                        c.Question.Id,
                        c.Question.Text,
                        c.Score,
                        c.IsEligible,
                        decision.Pool.Contains(c),
                        c == decision.Chosen))]),
        };
    }

    private QuestionDecision Decide(Evidence evidence, TasteBelief belief, QuizStatus status, Random? random)
    {
        if (status.Dimensions.Select(d => d.PendingTiles).FirstOrDefault(t => t is not null) is { } tiles)
        {
            return AskTiles(tiles, belief);
        }

        var pending = status.Dimensions
            .Where(d => d.Dimension.AlwaysAsk && d.QuestionsAsked == 0 && d.AskableCount > 0)
            .ToList();
        var unsettled = status.Dimensions.Where(d => !d.IsSettled).ToList();

        if (pending.Count > 0 && status.AnswerCount + pending.Count >= options.MaxQuestions)
        {
            return AskAlways(pending[0], belief);
        }

        if (status.AnswerCount >= options.MaxQuestions)
        {
            return Stop(StopReasons.MaxQuestions);
        }

        if (unsettled.Count > 0)
        {
            if (status.TraitCount < options.MaxTraitQuestions
                && AskTrait(belief, status, unsettled, random) is { } trait)
            {
                return trait;
            }

            return AskOption(evidence, belief, unsettled, random);
        }

        return pending.Count > 0 ? AskAlways(pending[0], belief) : Stop(StopReasons.Settled);
    }

    private QuestionDecision? AskTrait(
        TasteBelief belief,
        QuizStatus status,
        List<DimensionStatus> unsettled,
        Random? random)
    {
        var candidates = catalog.TraitQuestions
            .Where(q => !status.AnsweredIds.Contains(q.Id))
            .Select(q =>
            {
                var gain = unsettled.Sum(d => GetTraitGain(belief[d.Dimension.Id], q.Trait));
                return new QuestionCandidate(new AskedQuestion(q.Id, q.Text), gain, gain >= options.MinGain && gain > Tolerance);
            })
            .ToList();

        var (chosen, pool) = Choose(candidates, random);

        return chosen is null ? null : new QuestionDecision(QuestionKinds.Trait, null, candidates, chosen, pool, null);
    }

    private QuestionDecision AskOption(
        Evidence evidence,
        TasteBelief belief,
        List<DimensionStatus> unsettled,
        Random? random)
    {
        var lastDimension = GetLastDimension(evidence);
        var others = unsettled.Where(d => d.Dimension.Id != lastDimension).ToList();
        var dimension = GetLeastSettled(others.Count > 0 ? others : unsettled);
        var candidates = GetOptionCandidates(dimension, belief);
        var (chosen, pool) = Choose(candidates, random);

        return new QuestionDecision(QuestionKinds.Option, dimension.Dimension.Id, candidates, chosen, pool, null);
    }

    private static QuestionDecision AskAlways(DimensionStatus dimension, TasteBelief belief)
    {
        var candidates = GetOptionCandidates(dimension, belief);
        var chosen = candidates.MaxBy(c => c.Score);

        return new QuestionDecision(QuestionKinds.AlwaysAsk, dimension.Dimension.Id, candidates, chosen, [], null);
    }

    private static QuestionDecision AskTiles(GroupQuestion tiles, TasteBelief belief)
    {
        var question = new AskedQuestion(tiles.TilesId, GroupQuestion.TilesText) { Options = tiles.Options };
        var candidate = new QuestionCandidate(question, GetAverageProbability(tiles, belief), true);

        return new QuestionDecision(QuestionKinds.Tiles, tiles.Dimension.Id, [candidate], candidate, [], null);
    }

    private static double GetAverageProbability(GroupQuestion group, TasteBelief belief) =>
        group.Options.Average(o => belief[group.Dimension.Id].Probability(o.Id));

    private static DimensionStatus GetLeastSettled(List<DimensionStatus> dimensions)
    {
        var least = dimensions[0];
        foreach (var dimension in dimensions.Skip(1))
        {
            var difference = dimension.ShortlistMass - least.ShortlistMass;
            if (difference < -Tolerance || (difference <= Tolerance && dimension.QuestionsAsked < least.QuestionsAsked))
            {
                least = dimension;
            }
        }

        return least;
    }

    private static QuestionDecision Stop(string reason) => new(null, null, [], null, [], reason);

    private static List<QuestionCandidate> GetOptionCandidates(DimensionStatus dimension, TasteBelief belief) =>
        [
            .. dimension.AskableGroups.Select(g =>
                new QuestionCandidate(new AskedQuestion(g.Id, g.Text), GetAverageProbability(g, belief), true)),
            .. dimension.AskableOptions.Select(o =>
                new QuestionCandidate(new AskedQuestion(o.Id, o.Text), belief[o.Dimension.Id].Probability(o.Option.Id), true)),
        ];

    private (QuestionCandidate? Chosen, IReadOnlyList<QuestionCandidate> Pool) Choose(
        List<QuestionCandidate> candidates,
        Random? random)
    {
        QuestionCandidate? best = null;
        foreach (var candidate in candidates.Where(c => c.IsEligible))
        {
            if (best is null || candidate.Score > best.Score + Tolerance)
            {
                best = candidate;
            }
        }

        if (best is null)
        {
            return (null, []);
        }

        var threshold = best.Score * (1 - options.QuestionSpread) - Tolerance;
        var pool = candidates.Where(c => c.IsEligible && c.Score >= threshold).ToList();

        return (random is null || pool.Count == 1 ? best : PickWeighted(pool, random), pool);
    }

    private static QuestionCandidate PickWeighted(List<QuestionCandidate> pool, Random random)
    {
        var target = random.NextDouble() * pool.Sum(c => c.Score);

        foreach (var candidate in pool)
        {
            target -= candidate.Score;
            if (target < 0)
            {
                return candidate;
            }
        }

        return pool[^1];
    }

    private double GetTraitGain(DimensionBelief belief, string trait)
    {
        var yes = belief.Values.Select(v => calculator.GetTraitYesProbability(v, trait)).ToList();
        var yesWeights = belief.Weights.Zip(yes, (w, y) => w * y).ToList();
        var noWeights = belief.Weights.Zip(yes, (w, y) => w * (1 - y)).ToList();
        var expected = yesWeights.Sum() * Entropies.Of(yesWeights) + noWeights.Sum() * Entropies.Of(noWeights);

        return Math.Max(0, belief.Entropy() - expected);
    }

    private string? GetLastDimension(Evidence evidence)
    {
        var lastId = evidence.Answers.LastOrDefault()?.QuestionId;

        return catalog.GetOptionQuestions().FirstOrDefault(q => q.Id == lastId)?.Dimension.Id
            ?? catalog.GetGroupQuestions().FirstOrDefault(g => g.Id == lastId || g.TilesId == lastId)?.Dimension.Id;
    }

    private double GetProgress(QuizStatus status, bool isDone)
    {
        if (isDone)
        {
            return 1;
        }

        var progress = status.Dimensions
            .Where(d => d.IsRelevance)
            .Select(GetProgress)
            .DefaultIfEmpty(1)
            .Average();

        return Math.Min(MaxUnfinishedProgress, progress);
    }

    private double GetProgress(DimensionStatus dimension)
    {
        if (dimension.IsSettled)
        {
            return 1;
        }

        return dimension.HasYes
            ? 0.5 + 0.5 * dimension.QuestionsAskedAfterYes / options.QuestionsAfterYes
            : 0.5 * dimension.QuestionsAsked / (dimension.QuestionsAsked + dimension.AskableCount);
    }
}

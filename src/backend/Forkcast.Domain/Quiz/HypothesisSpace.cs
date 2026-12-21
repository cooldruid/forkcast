using Forkcast.Domain.Questions;

namespace Forkcast.Domain.Quiz;

public sealed class HypothesisSpace
{
    public const int MaxHypotheses = 50_000;

    private const double NoOpinion = 0.5;

    private readonly Dictionary<string, double[]> _traitValues;
    private readonly double[] _noOpinion;

    public HypothesisSpace(QuestionCatalog catalog, QuizOptions options)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(options);

        var relevanceIds = catalog.Questions
            .Where(q => q.Options.All(o => o.MaxMinutes is null))
            .Select(q => q.Id)
            .ToHashSet();

        var hypotheses = new List<Hypothesis>();
        Enumerate(catalog.Questions, 0, [], 1, relevanceIds, options.MinTerms, hypotheses);

        if (hypotheses.Count == 0)
        {
            throw new InvalidOperationException(
                $"No option combination has at least {options.MinTerms} search terms; check MinTerms and anyPrior.");
        }

        Hypotheses = hypotheses;
        _noOpinion = [.. Enumerable.Repeat(NoOpinion, hypotheses.Count)];
        _traitValues = catalog.Questions
            .SelectMany(q => q.Options)
            .SelectMany(o => o.Traits.Keys)
            .Distinct()
            .ToDictionary(trait => trait, trait => hypotheses.Select(h => GetTraitValue(h, trait)).ToArray());
    }

    public IReadOnlyList<Hypothesis> Hypotheses { get; }

    public IReadOnlyList<double> GetTraitValues(string trait) =>
        _traitValues.TryGetValue(trait, out var values) ? values : _noOpinion;

    private static void Enumerate(
        IReadOnlyList<Question> questions,
        int index,
        Dictionary<string, AnswerOption> selections,
        double prior,
        HashSet<string> relevanceIds,
        int minTerms,
        List<Hypothesis> hypotheses)
    {
        if (index == questions.Count)
        {
            if (selections.Keys.Count(relevanceIds.Contains) >= minTerms)
            {
                if (hypotheses.Count == MaxHypotheses)
                {
                    throw new InvalidOperationException(
                        $"The questions make more than {MaxHypotheses} option combinations.");
                }

                hypotheses.Add(new Hypothesis(new Dictionary<string, AnswerOption>(selections), prior)
                {
                    QueryKeys = GetQueryKeys(questions, selections, relevanceIds, minTerms),
                });
            }

            return;
        }

        var question = questions[index];

        foreach (var option in question.Options)
        {
            selections[question.Id] = option;
            Enumerate(questions, index + 1, selections, prior * option.Prior, relevanceIds, minTerms, hypotheses);
            selections.Remove(question.Id);
        }

        if (question.AnyPrior is { } anyPrior)
        {
            Enumerate(questions, index + 1, selections, prior * anyPrior, relevanceIds, minTerms, hypotheses);
        }
    }

    private static string[] GetQueryKeys(
        IReadOnlyList<Question> questions,
        Dictionary<string, AnswerOption> selections,
        HashSet<string> relevanceIds,
        int minTerms)
    {
        var relevant = questions
            .Where(q => relevanceIds.Contains(q.Id) && selections.ContainsKey(q.Id))
            .Select(q => $"{q.Id}:{selections[q.Id].Id}")
            .ToList();
        var minSize = Math.Max(1, minTerms);

        return [.. Enumerable.Range(1, (1 << relevant.Count) - 1)
            .Select(mask => relevant.Where((_, i) => (mask & (1 << i)) != 0).ToList())
            .Where(subset => subset.Count >= minSize)
            .Select(subset => string.Join('|', subset))];
    }

    private static double GetTraitValue(Hypothesis hypothesis, string trait)
    {
        var values = hypothesis.Selections.Values
            .Where(o => o.Traits.ContainsKey(trait))
            .Select(o => o.Traits[trait])
            .ToList();

        return values.Count > 0 ? values.Average() : NoOpinion;
    }
}

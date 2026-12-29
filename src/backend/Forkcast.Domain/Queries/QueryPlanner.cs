using Forkcast.Domain.Questions;
using Forkcast.Domain.Quiz;

namespace Forkcast.Domain.Queries;

public sealed class QueryPlanner(QuestionCatalog catalog, QueryBuilder queryBuilder, QuizOptions options)
{
    private const int SeedMultiplier = 1_000_003;
    private const double TieTolerance = 1e-9;

    public BatchPlan Plan(
        TasteBelief belief, Evidence evidence, IReadOnlyList<string> baseTerms, int seed, int round)
    {
        ArgumentNullException.ThrowIfNull(belief);
        ArgumentNullException.ThrowIfNull(evidence);
        ArgumentNullException.ThrowIfNull(baseTerms);

        var random = new Random(unchecked(seed * SeedMultiplier + round));

        var liked = GetLikedOptions(belief, evidence);
        var shortlists = catalog.Questions
            .Where(q => q.IsRelevance)
            .Select(q => (Question: q, Values: belief[q.Id].Shortlist(GetShortlistSize(q, liked), random, liked.GetValueOrDefault(q.Id))))
            .ToList();
        var fixedSelections = GetFixedSelections(belief, random);
        var (combinations, shortened) = GetCombinations(belief, evidence, shortlists, fixedSelections, liked, random);

        var best = PickBest(combinations);
        var total = combinations.Sum(c => c.Score);
        var queries = PickSpread(combinations, shortened, best, liked)
            .OrderByDescending(c => c.Score)
            .Prepend(best)
            .Select(c => CreateQuery(c.Selections, evidence, baseTerms, c.Score / total))
            .DistinctBy(q => q.Text, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var texts = queries.Select(q => q.Text).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var fallbacks = GetFallbacks(best.Selections, evidence, baseTerms, best.Score / total)
            .Where(q => texts.Add(q.Text))
            .ToList();

        return new BatchPlan { Queries = queries, Fallbacks = fallbacks };
    }

    private Dictionary<string, HashSet<string>> GetLikedOptions(TasteBelief belief, Evidence evidence)
    {
        var yes = AnswerExpander.Expand(catalog, evidence.Answers)
            .Where(a => a.Value == AnswerValues.Yes)
            .Select(a => a.QuestionId)
            .ToHashSet();

        return catalog.GetOptionQuestions()
            .Where(q => q.Dimension.IsRelevance
                && yes.Contains(q.Id)
                && belief[q.Dimension.Id].Probability(q.Option.Id) > 0)
            .GroupBy(q => q.Dimension.Id, q => q.Option.Id)
            .ToDictionary(g => g.Key, g => g.ToHashSet());
    }

    private int GetShortlistSize(Question question, Dictionary<string, HashSet<string>> liked)
    {
        var yeses = liked.TryGetValue(question.Id, out var optionIds) ? optionIds.Count : 0;

        return Math.Min(Math.Max(options.ShortlistSize, yeses + 1), options.MaxShortlistSize);
    }

    private List<QueryCombination> PickSpread(
        List<QueryCombination> combinations,
        List<QueryCombination> shortened,
        QueryCombination best,
        Dictionary<string, HashSet<string>> liked)
    {
        var dimensions = catalog.Questions.Where(q => q.IsRelevance).Select(q => q.Id).ToList();
        var remaining = combinations.Where(c => c != best).OrderByDescending(c => c.SamplingKey).ToList();
        var uses = new Dictionary<(string Dimension, string? Option), int>();
        var picked = new List<QueryCombination>();
        Pick(best);
        foreach (var combination in shortened.Take(options.QueriesPerBatch - 1))
        {
            Pick(combination);
        }

        while (picked.Count < options.QueriesPerBatch && remaining.Count > 0)
        {
            var next = remaining
                .OrderBy(CountOverLimit)
                .ThenByDescending(c => picked.Count < options.LikedQueries + shortened.Count && IsAllLiked(c))
                .ThenByDescending(CountLikedNotYetSearched)
                .First();
            Pick(next);
            remaining.Remove(next);
        }

        return picked.Skip(1).ToList();

        void Pick(QueryCombination combination)
        {
            picked.Add(combination);
            foreach (var dimension in dimensions)
            {
                var key = (dimension, GetOptionId(combination, dimension));
                uses[key] = uses.GetValueOrDefault(key) + 1;
            }
        }

        int CountOverLimit(QueryCombination combination) => dimensions.Count(dimension =>
        {
            var optionId = GetOptionId(combination, dimension);
            var limit = optionId is null ? options.MaxQueriesPerOption - 1 : options.MaxQueriesPerOption;

            return uses.GetValueOrDefault((dimension, optionId)) >= limit;
        });

        bool IsAllLiked(QueryCombination combination) => liked.All(l =>
            GetOptionId(combination, l.Key) is { } optionId && l.Value.Contains(optionId));

        int CountLikedNotYetSearched(QueryCombination combination) => liked.Count(l =>
            GetOptionId(combination, l.Key) is { } optionId
            && l.Value.Contains(optionId)
            && !uses.ContainsKey((l.Key, optionId)));
    }

    private static string? GetOptionId(QueryCombination combination, string dimension) =>
        combination.Selections.TryGetValue(dimension, out var option) ? option.Id : null;

    private Dictionary<string, AnswerOption> GetFixedSelections(TasteBelief belief, Random random)
    {
        var selections = new Dictionary<string, AnswerOption>();

        foreach (var question in catalog.Questions.Where(q => !q.IsRelevance))
        {
            if (belief[question.Id].Shortlist(1, random).FirstOrDefault() is { } option)
            {
                selections[question.Id] = option;
            }
        }

        return selections;
    }

    private (List<QueryCombination> Combinations, List<QueryCombination> Shortened) GetCombinations(
        TasteBelief belief,
        Evidence evidence,
        List<(Question Question, IReadOnlyList<AnswerOption?> Values)> shortlists,
        Dictionary<string, AnswerOption> fixedSelections,
        Dictionary<string, HashSet<string>> liked,
        Random random)
    {
        var traitAnswers = evidence.Answers
            .Where(a => a.Value is AnswerValues.Yes or AnswerValues.No)
            .Select(a => (Trait: catalog.TraitQuestions.FirstOrDefault(q => q.Id == a.QuestionId)?.Trait, IsYes: a.Value == AnswerValues.Yes))
            .Where(a => a.Trait is not null)
            .ToList();

        var combinations = new List<(Dictionary<string, AnswerOption> Selections, double BaseWeight)>
        {
            (new Dictionary<string, AnswerOption>(fixedSelections), 1),
        };

        foreach (var (question, values) in shortlists)
        {
            var dimension = belief[question.Id];
            var weighted = values
                .Select(value => (Value: value, Weight: dimension.BaseWeights[dimension.Values.Index().First(v => v.Item == value).Index]))
                .ToList();

            combinations =
            [
                .. combinations.SelectMany(c => weighted.Select(w =>
                {
                    var selections = new Dictionary<string, AnswerOption>(c.Selections);
                    if (w.Value is not null)
                    {
                        selections[question.Id] = w.Value;
                    }

                    return (selections, c.BaseWeight * w.Weight);
                })),
            ];
        }

        var scored = combinations
            .Select(c => (c.Selections, Terms: CountTerms(c.Selections), Score: c.BaseWeight * GetTraitFactor(c.Selections, traitAnswers)))
            .ToList();

        var maxTerms = scored.Max(c => c.Terms);
        var minTerms = Math.Min(options.MinTerms, maxTerms);
        var eligible = scored.Where(c => c.Terms >= minTerms).ToList();
        var fitting = eligible.Where(c => GoTogether(c.Selections)).ToList();
        var kept = fitting.Count > 0 ? fitting : eligible;
        var useScores = kept.Any(c => c.Score > 0);
        var usable = kept.Where(c => !useScores || c.Score > 0).ToList();
        var shortened = Shorten(
            [.. eligible.Where(c => !useScores || c.Score > 0).Select(c => (c.Selections, c.Score))],
            [.. usable.Select(c => c.Selections)],
            liked,
            random);

        return (
            [.. usable.Select(c => CreateCombination(c.Selections, useScores ? c.Score : 1))],
            [.. shortened.Select(c => CreateCombination(c.Selections, useScores ? c.Score : 1))]);

        int CountTerms(Dictionary<string, AnswerOption> selections) =>
            selections.Keys.Count(id => !fixedSelections.ContainsKey(id));

        QueryCombination CreateCombination(Dictionary<string, AnswerOption> selections, double score) => new(
            selections,
            CountTerms(selections),
            score,
            random.NextDouble(),
            Math.Log(random.NextDouble()) / Math.Pow(score, options.PlanSharpness));
    }

    private List<(Dictionary<string, AnswerOption> Selections, double Score)> Shorten(
        List<(Dictionary<string, AnswerOption> Selections, double Score)> eligible,
        List<Dictionary<string, AnswerOption>> usable,
        Dictionary<string, HashSet<string>> liked,
        Random random)
    {
        var shortened = new List<(Dictionary<string, AnswerOption> Selections, double Score)>();
        var likedOptions = catalog.GetOptionQuestions()
            .Where(q => liked.TryGetValue(q.Dimension.Id, out var ids) && ids.Contains(q.Option.Id));

        foreach (var (dimension, option) in likedOptions)
        {
            if (usable.Concat(shortened.Select(s => s.Selections)).Any(Has))
            {
                continue;
            }

            var candidates = eligible
                .Where(c => Has(c.Selections))
                .Select(c => (
                    Selections: c.Selections
                        .Where(s => s.Key == dimension.Id
                            || (Accepts(option, s.Key, s.Value) && Accepts(s.Value, dimension.Id, option)))
                        .ToDictionary(),
                    c.Score))
                .Where(c => GoTogether(c.Selections))
                .OrderByDescending(c => c.Selections.Count(s => liked.TryGetValue(s.Key, out var ids) && ids.Contains(s.Value.Id)))
                .ThenByDescending(c => c.Selections.Count)
                .ThenByDescending(c => c.Score)
                .ThenBy(_ => random.Next())
                .ToList();

            if (candidates.Count > 0)
            {
                shortened.Add(candidates[0]);
            }

            bool Has(Dictionary<string, AnswerOption> selections) =>
                selections.TryGetValue(dimension.Id, out var selected) && selected.Id == option.Id;
        }

        return shortened;
    }

    private bool GoTogether(Dictionary<string, AnswerOption> selections) =>
        selections.All(option => selections.All(other =>
            option.Key == other.Key || Accepts(option.Value, other.Key, other.Value)));

    private bool Accepts(AnswerOption option, string otherDimension, AnswerOption other)
    {
        if (option.GoesWith.Count == 0)
        {
            return true;
        }

        var named = catalog.Questions
            .First(q => q.Id == otherDimension)
            .Groups
            .Where(g => option.GoesWith.Contains(g.Id))
            .ToList();

        return named.Count == 0 || named.Any(g => g.Options.Any(o => o.Id == other.Id));
    }

    private double GetTraitFactor(
        Dictionary<string, AnswerOption> selections, List<(string? Trait, bool IsYes)> traitAnswers)
    {
        var factor = 1.0;

        foreach (var (trait, isYes) in traitAnswers)
        {
            var values = selections.Values.Where(o => o.Traits.ContainsKey(trait!)).Select(o => o.Traits[trait!]).ToList();
            var yes = options.GetTraitYesProbability(values.Count > 0 ? values.Average() : 0.5);
            factor *= isYes ? yes : 1 - yes;
        }

        return factor;
    }

    private static QueryCombination PickBest(List<QueryCombination> combinations)
    {
        var top = combinations.Max(c => c.Score);

        return combinations
            .Where(c => c.Score >= top * (1 - TieTolerance))
            .MaxBy(c => c.TieBreak)!;
    }

    private IEnumerable<PlannedQuery> GetFallbacks(
        IReadOnlyDictionary<string, AnswerOption> best,
        Evidence evidence,
        IReadOnlyList<string> baseTerms,
        double weight)
    {
        var remaining = new Dictionary<string, AnswerOption>(best);
        var hasIngredients = evidence.GetWantedIngredients().Count > 0;

        foreach (var question in catalog.Questions.Where(q => remaining.ContainsKey(q.Id)).OrderBy(q => q.DropOrder))
        {
            remaining.Remove(question.Id);
            if (remaining.Count == 0 && !hasIngredients)
            {
                yield break;
            }

            yield return CreateQuery(new Dictionary<string, AnswerOption>(remaining), evidence, baseTerms, weight);
        }
    }

    private PlannedQuery CreateQuery(
        IReadOnlyDictionary<string, AnswerOption> selections,
        Evidence evidence,
        IReadOnlyList<string> baseTerms,
        double weight)
    {
        var answers = evidence.ToAnswers(selections);
        IReadOnlyList<string> leadingTerms = evidence.Diet is { } diet ? [diet, .. baseTerms] : baseTerms;
        return new PlannedQuery(queryBuilder.Build(answers, leadingTerms).Variants[0], answers, selections, weight);
    }
}

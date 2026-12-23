using Forkcast.Domain.Questions;

namespace Forkcast.Domain.Queries;

public sealed class QueryBuilder(QuestionCatalog catalog)
{
    public const int MaxVariants = 4;
    public const int MaxIngredientsPerQuery = 2;

    private const string Suffix = "recipe";

    public QueryPlan Build(Answers answers, IReadOnlyList<string> baseTerms)
    {
        ArgumentNullException.ThrowIfNull(answers);
        ArgumentNullException.ThrowIfNull(baseTerms);

        var selected = GetSelectedAnswers(answers);
        var ingredients = answers.GetWantedIngredients();

        var variants = GetVariants(selected, ingredients, baseTerms)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(MaxVariants)
            .ToList();

        var fallbacks = GetFallbacks(selected, ingredients, baseTerms)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Except(variants, StringComparer.OrdinalIgnoreCase)
            .ToList();

        return new QueryPlan { Variants = variants, Fallbacks = fallbacks };
    }

    private List<SelectedAnswer> GetSelectedAnswers(Answers answers)
    {
        var selected = new List<SelectedAnswer>();

        foreach (var question in catalog.Questions.OrderBy(q => q.QueryPosition))
        {
            if (question.GetSelectedOption(answers) is { } option)
            {
                selected.Add(new SelectedAnswer(question, option));
            }
        }

        return selected;
    }

    private static IEnumerable<string> GetVariants(
        List<SelectedAnswer> selected, IReadOnlyList<string> ingredients, IReadOnlyList<string> baseTerms)
    {
        var primaryTerms = selected.Select(PrimaryTerm).ToList();
        var baseIngredients = ingredients.Take(MaxIngredientsPerQuery).ToList();

        yield return Compose(baseTerms, primaryTerms, baseIngredients);

        foreach (var extra in ingredients.Skip(MaxIngredientsPerQuery))
        {
            yield return Compose(baseTerms, primaryTerms, [.. baseIngredients.Take(MaxIngredientsPerQuery - 1), extra]);
        }

        for (var i = 0; i < selected.Count; i++)
        {
            foreach (var alternative in selected[i].Option.Terms.Skip(1))
            {
                var terms = new List<string>(primaryTerms) { [i] = alternative };
                yield return Compose(baseTerms, terms, baseIngredients);
            }
        }

        foreach (var dropped in selected.OrderBy(s => s.Question.DropOrder).SkipLast(1))
        {
            yield return Compose(baseTerms, selected.Where(s => s != dropped).Select(PrimaryTerm), baseIngredients);
        }
    }

    private static IEnumerable<string> GetFallbacks(
        List<SelectedAnswer> selected, IReadOnlyList<string> ingredients, IReadOnlyList<string> baseTerms)
    {
        var remaining = new List<SelectedAnswer>(selected);
        var baseIngredients = ingredients.Take(MaxIngredientsPerQuery).ToList();

        foreach (var dropped in selected.OrderBy(s => s.Question.DropOrder))
        {
            remaining.Remove(dropped);
            if (remaining.Count == 0 && baseIngredients.Count == 0)
            {
                yield break;
            }

            yield return Compose(baseTerms, remaining.Select(PrimaryTerm), baseIngredients);
        }
    }

    private static string PrimaryTerm(SelectedAnswer answer) => answer.Option.Terms[0];

    private static string Compose(
        IEnumerable<string> baseTerms, IEnumerable<string> terms, IEnumerable<string> ingredients) =>
        string.Join(' ', baseTerms
            .Concat(terms)
            .Concat(ingredients)
            .Select(TextNormalizer.Normalize)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Append(Suffix));
}

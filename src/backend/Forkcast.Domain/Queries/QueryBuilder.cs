using Forkcast.Domain.Questions;

namespace Forkcast.Domain.Queries;

public sealed class QueryBuilder(QuestionCatalog catalog)
{
    public const int MaxVariants = 4;
    public const int MaxIngredientsPerQuery = 2;

    private const string Suffix = "recipe";

    public QueryPlan Build(Answers answers)
    {
        ArgumentNullException.ThrowIfNull(answers);

        var selected = GetSelectedAnswers(answers);
        var ingredients = answers.GetWantedIngredients();

        var variants = GetVariants(selected, ingredients)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(MaxVariants)
            .ToList();

        var fallbacks = GetFallbacks(selected, ingredients)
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

    private IEnumerable<string> GetVariants(List<SelectedAnswer> selected, IReadOnlyList<string> ingredients)
    {
        var baseTerms = selected.Select(PrimaryTerm).ToList();
        var baseIngredients = ingredients.Take(MaxIngredientsPerQuery).ToList();

        yield return Compose(baseTerms, baseIngredients);

        foreach (var extra in ingredients.Skip(MaxIngredientsPerQuery))
        {
            yield return Compose(baseTerms, [.. baseIngredients.Take(MaxIngredientsPerQuery - 1), extra]);
        }

        for (var i = 0; i < selected.Count; i++)
        {
            foreach (var alternative in selected[i].Option.Terms.Skip(1))
            {
                var terms = new List<string>(baseTerms) { [i] = alternative };
                yield return Compose(terms, baseIngredients);
            }
        }

        foreach (var dropped in selected.OrderBy(s => s.Question.DropOrder).SkipLast(1))
        {
            yield return Compose(selected.Where(s => s != dropped).Select(PrimaryTerm), baseIngredients);
        }
    }

    private IEnumerable<string> GetFallbacks(List<SelectedAnswer> selected, IReadOnlyList<string> ingredients)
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

            yield return Compose(remaining.Select(PrimaryTerm), baseIngredients);
        }
    }

    private static string PrimaryTerm(SelectedAnswer answer) => answer.Option.Terms[0];

    private string Compose(IEnumerable<string> terms, IEnumerable<string> ingredients) =>
        string.Join(' ', catalog.BaseTerms
            .Concat(terms)
            .Concat(ingredients)
            .Select(TextNormalizer.Normalize)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Append(Suffix));
}

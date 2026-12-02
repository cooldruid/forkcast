namespace Forkcast.Domain.Questions;

public sealed class AnswerResolver(QuestionCatalog catalog, Random random)
{
    public const int RandomQuestionCount = 2;

    public ResolvedAnswers Resolve(Answers answers)
    {
        ArgumentNullException.ThrowIfNull(answers);

        if (catalog.Questions.Any(q => q.GetSelectedOption(answers) is not null)
            || answers.GetWantedIngredients().Count > 0)
        {
            return new ResolvedAnswers { Answers = answers, RandomPicks = [] };
        }

        var unwanted = TextNormalizer.NormalizeAll(answers.NegativeIngredients);
        var picks = new List<RandomPick>();

        foreach (var question in catalog.Questions.OrderByDescending(q => q.DropOrder))
        {
            var allowed = question.Options.Where(o => !MatchesAny(o, unwanted)).ToList();
            if (allowed.Count > 0)
            {
                var option = allowed[random.Next(allowed.Count)];
                picks.Add(new RandomPick(question.Id, option.Id, option.Label));
            }

            if (picks.Count == RandomQuestionCount)
            {
                break;
            }
        }

        return new ResolvedAnswers
        {
            Answers = answers with
            {
                Selections = picks.ToDictionary(p => p.QuestionId, string? (p) => p.OptionId),
            },
            RandomPicks = picks,
        };
    }

    private static bool MatchesAny(AnswerOption option, List<string> unwanted) =>
        option.Terms.Any(term => unwanted.Any(u =>
            term.Contains(u, StringComparison.OrdinalIgnoreCase)
            || u.Contains(term, StringComparison.OrdinalIgnoreCase)));
}

using Forkcast.Domain.Questions;

namespace Forkcast.Domain.Quiz;

public static class AnswerExpander
{
    public static IReadOnlyList<QuizAnswer> Expand(QuestionCatalog catalog, IReadOnlyList<QuizAnswer> answers)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(answers);

        var groups = catalog.GetGroupQuestions().ToDictionary(g => g.Id);
        var tileIds = groups.Values.Select(g => g.TilesId).ToHashSet();
        var expanded = new List<QuizAnswer>();

        foreach (var answer in answers)
        {
            if (groups.TryGetValue(answer.QuestionId, out var group))
            {
                var tiles = answers.LastOrDefault(a => a.QuestionId == group.TilesId);
                expanded.AddRange(ExpandGroup(group, answer, tiles));
            }
            else if (!tileIds.Contains(answer.QuestionId))
            {
                expanded.Add(answer);
            }
        }

        return expanded;
    }

    private static IEnumerable<QuizAnswer> ExpandGroup(GroupQuestion group, QuizAnswer answer, QuizAnswer? tiles)
    {
        if (answer.Value is not (AnswerValues.Yes or AnswerValues.No))
        {
            return [];
        }

        return group.Options.Select(option =>
        {
            var isYes = answer.Value == AnswerValues.Yes
                && (tiles is null
                    || (tiles.Value == AnswerValues.Yes && (tiles.Picks.Count == 0 || tiles.Picks.Contains(option.Id))));

            return new QuizAnswer(
                new OptionQuestion(group.Dimension, option).Id,
                isYes ? AnswerValues.Yes : AnswerValues.No);
        });
    }
}

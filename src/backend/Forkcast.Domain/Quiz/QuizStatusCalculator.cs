using Forkcast.Domain.Questions;

namespace Forkcast.Domain.Quiz;

public sealed class QuizStatusCalculator(QuestionCatalog catalog, QuizOptions options)
{
    private const double Tolerance = 1e-9;
    private const int MinGroupSize = 2;

    public QuizStatus Calculate(Evidence evidence, TasteBelief belief)
    {
        ArgumentNullException.ThrowIfNull(evidence);
        ArgumentNullException.ThrowIfNull(belief);

        var knownIds = catalog.GetOptionQuestions()
            .Select(q => q.Id)
            .Concat(catalog.GetGroupQuestions().SelectMany(g => new[] { g.Id, g.TilesId }))
            .ToHashSet();
        var traitIds = catalog.TraitQuestions.Select(q => q.Id).ToHashSet();
        var answered = evidence.Answers
            .Select(a => a.QuestionId)
            .Where(id => knownIds.Contains(id) || traitIds.Contains(id))
            .ToHashSet();
        var yesIds = AnswerExpander.Expand(catalog, evidence.Answers)
            .Where(a => a.Value == AnswerValues.Yes)
            .Select(a => a.QuestionId)
            .ToHashSet();

        var dimensions = catalog.Questions
            .Select(question => GetDimensionStatus(question, belief[question.Id], evidence, answered, yesIds))
            .ToList();

        return new QuizStatus(answered.Count, answered.Count(traitIds.Contains), answered, dimensions);
    }

    private DimensionStatus GetDimensionStatus(
        Question question,
        DimensionBelief belief,
        Evidence evidence,
        HashSet<string> answered,
        HashSet<string> yesIds)
    {
        var groups = question.Groups.Select(g => new GroupQuestion(question, g, g.Options)).ToList();
        var pendingTiles = groups
            .Where(g => IsYes(evidence, g.Id) && !answered.Contains(g.TilesId))
            .Select(g => g with { Options = [.. g.Options.Where(IsPossible)] })
            .FirstOrDefault(g => g.Options.Count >= MinGroupSize);

        var questionIds = question.Options
            .Select(o => new OptionQuestion(question, o).Id)
            .Concat(groups.Select(g => g.Id))
            .ToHashSet();
        var askedIds = evidence.Answers.Select(a => a.QuestionId).Where(questionIds.Contains).Distinct().ToList();
        var firstYes = askedIds.FindIndex(HasYesAnswer);
        var hasYes = firstYes >= 0;
        var askedAfterFirstYes = hasYes ? askedIds.Count - firstYes - 1 : 0;

        var unasked = question.Options
            .Where(o => !answered.Contains(new OptionQuestion(question, o).Id) && IsPossible(o))
            .ToList();
        var askableGroups = groups
            .Where(g => !answered.Contains(g.Id))
            .Select(g => g with { Options = [.. g.Options.Where(unasked.Contains)] })
            .Where(g => g.Options.Count >= MinGroupSize)
            .ToList();
        var grouped = groups
            .Where(g => answered.Contains(g.Id))
            .Concat(askableGroups)
            .SelectMany(g => g.Options)
            .ToHashSet();
        var askableOptions = unasked
            .Where(o => !grouped.Contains(o))
            .Select(o => new OptionQuestion(question, o))
            .ToList();

        var mass = belief.ShortlistMass(options.ShortlistSize);
        var isRelevance = question.IsRelevance;
        var isSettled = !isRelevance
            || (askableOptions.Count == 0 && askableGroups.Count == 0)
            || (hasYes && askedAfterFirstYes >= options.QuestionsAfterYes);

        return new DimensionStatus(
            question,
            askedIds.Count,
            hasYes,
            askedAfterFirstYes,
            mass,
            isRelevance,
            isSettled,
            askableOptions,
            askableGroups,
            pendingTiles);

        bool IsPossible(AnswerOption option) => belief.Probability(option.Id) > Tolerance;

        bool HasYesAnswer(string questionId)
        {
            if (groups.FirstOrDefault(g => g.Id == questionId) is not { } group)
            {
                return IsYes(evidence, questionId);
            }

            return group.Id != pendingTiles?.Id
                && group.Options.Any(o => yesIds.Contains(new OptionQuestion(question, o).Id) && IsPossible(o));
        }
    }

    private static bool IsYes(Evidence evidence, string questionId) =>
        evidence.Answers.Any(a => a.QuestionId == questionId && a.Value == AnswerValues.Yes);
}

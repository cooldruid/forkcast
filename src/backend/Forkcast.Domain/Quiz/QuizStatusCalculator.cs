using Forkcast.Domain.Questions;

namespace Forkcast.Domain.Quiz;

public sealed class QuizStatusCalculator(QuestionCatalog catalog, QuizOptions options)
{
    private const double Tolerance = 1e-9;

    public QuizStatus Calculate(Evidence evidence, TasteBelief belief)
    {
        ArgumentNullException.ThrowIfNull(evidence);
        ArgumentNullException.ThrowIfNull(belief);

        var optionQuestions = catalog.GetOptionQuestions().ToDictionary(q => q.Id);
        var traitIds = catalog.TraitQuestions.Select(q => q.Id).ToHashSet();
        var answered = evidence.Answers
            .Select(a => a.QuestionId)
            .Where(id => optionQuestions.ContainsKey(id) || traitIds.Contains(id))
            .ToHashSet();

        var dimensions = catalog.Questions
            .Select(question => GetDimensionStatus(question, belief[question.Id], evidence, answered, optionQuestions))
            .ToList();

        return new QuizStatus(answered.Count, answered.Count(traitIds.Contains), answered, dimensions);
    }

    private DimensionStatus GetDimensionStatus(
        Question question,
        DimensionBelief belief,
        Evidence evidence,
        HashSet<string> answered,
        Dictionary<string, OptionQuestion> optionQuestions)
    {
        var answers = evidence.Answers
            .Where(a => optionQuestions.TryGetValue(a.QuestionId, out var o) && o.Dimension.Id == question.Id)
            .ToList();
        var askedIds = answers.Select(a => a.QuestionId).Distinct().ToList();
        var firstYes = answers.FirstOrDefault(a => a.Value == AnswerValues.Yes);
        var hasYes = firstYes is not null;
        var askedAfterFirstYes = firstYes is null ? 0 : askedIds.Count - askedIds.IndexOf(firstYes.QuestionId) - 1;
        var askable = question.Options
            .Select(o => new OptionQuestion(question, o))
            .Where(o => !answered.Contains(o.Id) && belief.Probability(o.Option.Id) > Tolerance)
            .ToList();
        var mass = belief.ShortlistMass(options.ShortlistSize);
        var isRelevance = question.IsRelevance;
        var isSettled = !isRelevance
            || askable.Count == 0
            || (hasYes && askedAfterFirstYes >= options.QuestionsAfterYes);

        return new DimensionStatus(
            question,
            askedIds.Count,
            hasYes,
            askedAfterFirstYes,
            mass,
            isRelevance,
            isSettled,
            askable);
    }
}

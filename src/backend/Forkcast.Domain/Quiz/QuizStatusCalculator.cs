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
            .Select(question => GetDimensionStatus(question, belief[question.Id], answered, optionQuestions))
            .ToList();

        return new QuizStatus(answered.Count, answered.Count(traitIds.Contains), answered, dimensions);
    }

    private DimensionStatus GetDimensionStatus(
        Question question,
        DimensionBelief belief,
        HashSet<string> answered,
        Dictionary<string, OptionQuestion> optionQuestions)
    {
        var asked = answered.Count(id => optionQuestions.TryGetValue(id, out var o) && o.Dimension.Id == question.Id);
        var askable = question.Options
            .Select(o => new OptionQuestion(question, o))
            .Where(o => !answered.Contains(o.Id) && belief.Probability(o.Option.Id) > Tolerance)
            .ToList();
        var mass = belief.ShortlistMass(options.ShortlistSize);
        var isRelevance = question.Options.All(o => o.MaxMinutes is null);
        var isSettled = !isRelevance
            || mass >= options.SettledMass - Tolerance
            || asked >= options.MaxQuestionsPerDimension
            || askable.Count == 0;

        return new DimensionStatus(question, asked, mass, isRelevance, isSettled, askable);
    }
}

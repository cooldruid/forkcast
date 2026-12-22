using Forkcast.Domain.Questions;
using Forkcast.Domain.Quiz;

namespace Forkcast.Domain.Tests.Quiz;

internal static class TestQuiz
{
    public static readonly QuestionCatalog Catalog = new()
    {
        Questions =
        [
            new Question
            {
                Id = "format",
                QueryPosition = 2,
                DropOrder = 2,
                AnyPrior = 1,
                Effort = 2,
                Options =
                [
                    Option("soup", new() { ["warm"] = 0.9, ["light"] = 0.8 }),
                    Option("salad", new() { ["warm"] = 0.1, ["light"] = 0.8 }),
                ],
            },
            new Question
            {
                Id = "main",
                QueryPosition = 1,
                DropOrder = 3,
                AnyPrior = 1,
                Effort = 2,
                Options =
                [
                    Option("lentils", new() { ["warm"] = 0.7, ["light"] = 0.8 }),
                    Option("tofu", new() { ["light"] = 0.8 }),
                ],
            },
            new Question
            {
                Id = "time",
                QueryPosition = 0,
                DropOrder = 1,
                AnyPrior = 4,
                Options = [new AnswerOption { Id = "quick", Label = "Quick", Terms = ["quick"], MaxMinutes = 30 }],
            },
        ],
        TraitQuestions =
        [
            new TraitQuestion { Id = "warm", Text = "Something warm?", Trait = "warm" },
            new TraitQuestion { Id = "light", Text = "Something light?", Trait = "light" },
            new TraitQuestion { Id = "spicy", Text = "Spicy?", Trait = "spicy" },
        ],
    };

    public static AnswerOption Option(string id, Dictionary<string, double>? traits = null) => new()
    {
        Id = id,
        Label = id,
        Terms = [id],
        Traits = traits ?? [],
    };

    public static BeliefCalculator CreateCalculator(QuizOptions? options = null, QuestionCatalog? catalog = null)
    {
        options ??= new QuizOptions();
        catalog ??= Catalog;
        return new BeliefCalculator(catalog, new HypothesisSpace(catalog, options), options);
    }

    public static TasteCalculator CreateTasteCalculator(QuizOptions? options = null, QuestionCatalog? catalog = null) =>
        new(catalog ?? Catalog, options ?? new QuizOptions());

    public static double WeightOf(Belief belief, Func<Hypothesis, bool> predicate) =>
        belief.Hypotheses.Index().Where(h => predicate(h.Item)).Sum(h => belief.Weights[h.Index]);

    public static double WeightOf(Belief belief, string questionId, string optionId) =>
        WeightOf(belief, h => h.Contains(questionId, optionId));
}

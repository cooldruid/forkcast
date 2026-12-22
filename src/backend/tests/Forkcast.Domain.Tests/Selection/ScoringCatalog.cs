using Forkcast.Domain.Questions;
using Forkcast.Domain.Tests.Quiz;

namespace Forkcast.Domain.Tests.Selection;

internal static class ScoringCatalog
{
    public static QuestionCatalog Create(bool matchIngredients = true) => new()
    {
        Questions =
        [
            new Question
            {
                Id = "format",
                QueryPosition = 2,
                DropOrder = 2,
                AnyPrior = 1,
                Options = [TestQuiz.Option("soup"), TestQuiz.Option("salad")],
            },
            new Question
            {
                Id = "main",
                QueryPosition = 1,
                DropOrder = 3,
                AnyPrior = 1,
                MatchIngredients = matchIngredients,
                Options = [TestQuiz.Option("lentils"), TestQuiz.Option("tofu")],
            },
            new Question
            {
                Id = "time",
                QueryPosition = 0,
                DropOrder = 1,
                AnyPrior = 1,
                Options = [new AnswerOption { Id = "quick", Label = "Quick", Terms = ["quick"], MaxMinutes = 30 }],
            },
        ],
    };
}

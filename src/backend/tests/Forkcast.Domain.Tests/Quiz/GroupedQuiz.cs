using Forkcast.Domain.Questions;
using Forkcast.Domain.Quiz;

namespace Forkcast.Domain.Tests.Quiz;

internal static class GroupedQuiz
{
    private static readonly string[] NotForVegans = ["vegetarian", "vegan"];

    public static readonly QuestionCatalog Catalog = new()
    {
        Questions =
        [
            Grouped(
                "main",
                Group("legumes", TestQuiz.Option("chickpeas"), TestQuiz.Option("lentils"), TestQuiz.Option("beans")),
                Group(
                    "seafood",
                    TestQuiz.Option("fish") with { NotFor = NotForVegans },
                    TestQuiz.Option("shrimp") with { NotFor = NotForVegans }),
                Group("soy", TestQuiz.Option("tofu"))),
            Grouped(
                "cuisine",
                Group("asian", TestQuiz.Option("thai"), TestQuiz.Option("indian")),
                Group("latin", TestQuiz.Option("mexican"))),
            new Question
            {
                Id = "format",
                QueryPosition = 3,
                DropOrder = 3,
                AnyPrior = 1,
                Options = [TestQuiz.Option("soup"), TestQuiz.Option("salad")],
            },
        ],
    };

    public static QuestionPicker CreatePicker(QuizOptions? options = null, QuestionCatalog? catalog = null)
    {
        options ??= new QuizOptions();
        catalog ??= Catalog;

        return new QuestionPicker(
            catalog, new TasteCalculator(catalog, options), new QuizStatusCalculator(catalog, options), options);
    }

    public static QuizAnswer Yes(string questionId, params string[] picks) =>
        new(questionId, AnswerValues.Yes) { Picks = picks };

    public static QuizAnswer No(string questionId) => new(questionId, AnswerValues.No);

    public static QuizAnswer DontKnow(string questionId) => new(questionId, AnswerValues.DontKnow);

    public static Evidence Answered(params QuizAnswer[] answers) => new() { Answers = answers };

    public static OptionGroup Group(string id, params AnswerOption[] options) =>
        new() { Id = id, Label = id, Options = options };

    public static Question Grouped(string id, params OptionGroup[] groups) => new()
    {
        Id = id,
        QueryPosition = id == "main" ? 1 : 2,
        DropOrder = id == "main" ? 1 : 2,
        AnyPrior = 1,
        Options = [.. groups.SelectMany(g => g.Options)],
        Groups = groups,
    };
}

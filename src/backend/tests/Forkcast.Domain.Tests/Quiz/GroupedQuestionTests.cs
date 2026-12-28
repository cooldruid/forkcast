using Forkcast.Domain.Diagnostics;
using Forkcast.Domain.Questions;
using Forkcast.Domain.Quiz;
using static Forkcast.Domain.Tests.Quiz.GroupedQuiz;

namespace Forkcast.Domain.Tests.Quiz;

public class GroupedQuestionTests
{
    private static QuestionCatalog MainOnly(params OptionGroup[] groups) =>
        new() { Questions = [Grouped("main", groups)] };

    private static OptionGroup Legumes() => Group(
        "legumes", TestQuiz.Option("chickpeas"), TestQuiz.Option("lentils"), TestQuiz.Option("beans"));

    private static OptionGroup Grains() => Group("grains", TestQuiz.Option("rice"), TestQuiz.Option("pasta"));

    private static List<string> PlayAllNo(QuestionPicker picker, Evidence evidence)
    {
        var asked = new List<string>();
        while (picker.Next(evidence).Question is { } question && asked.Count < 30)
        {
            asked.Add(question.Id);
            evidence = evidence with { Answers = [.. evidence.Answers, No(question.Id)] };
        }

        return asked;
    }

    private static DimensionStatus GetMain(QuestionCatalog catalog, Evidence evidence)
    {
        var options = new QuizOptions();
        var belief = new TasteCalculator(catalog, options).Calculate(evidence);

        return new QuizStatusCalculator(catalog, options)
            .Calculate(evidence, belief)
            .Dimensions.Single(d => d.Dimension.Id == "main");
    }

    [Fact]
    public void Next_GroupsOfUnequalSize_ScoresAGroupByItsAverageProbability()
    {
        // Arrange
        var catalog = MainOnly(Legumes(), Group("pricey", TestQuiz.Option("a") with { Prior = 2 }, TestQuiz.Option("b")));
        var picker = CreatePicker(catalog: catalog);

        // Act
        var step = picker.Next(new Evidence());

        // Assert
        Assert.Equal("main/pricey", step.Question?.Id);
        Assert.Equal("pricey?", step.Question?.Text);
        Assert.Null(step.Question?.Options);
    }

    [Fact]
    public void Next_YesToGroup_ShowsItsTilesNext()
    {
        // Arrange
        var picker = CreatePicker();

        // Act
        var step = picker.Next(Answered(Yes("main/legumes")));

        // Assert
        Assert.Equal("main/legumes/options", step.Question?.Id);
        Assert.Equal("Which ones sound good?", step.Question?.Text);
        Assert.Equal(["chickpeas", "lentils", "beans"], step.Question?.Options?.Select(o => o.Id));
        Assert.Equal(QuestionKinds.Tiles, step.Trace!.QuestionKind);
    }

    [Fact]
    public void Next_TilesPendingAtMaxQuestions_ShowsThemAnyway()
    {
        // Arrange
        var picker = CreatePicker(new QuizOptions { MaxQuestions = 1 });
        var evidence = Answered(Yes("main/legumes"));

        // Act
        var pending = picker.Next(evidence);
        var done = picker.Next(evidence with { Answers = [.. evidence.Answers, Yes("main/legumes/options")] });

        // Assert
        Assert.Equal("main/legumes/options", pending.Question?.Id);
        Assert.Null(done.Question);
        Assert.Equal(StopReasons.MaxQuestions, done.Trace!.StopReason);
        Assert.Equal(2, done.Trace.AnswerCount);
    }

    [Fact]
    public void Next_DietLeavesOneOptionInATileScreen_AsksNoTiles()
    {
        // Arrange
        var catalog = MainOnly(Group(
            "mixed", TestQuiz.Option("fish") with { NotFor = ["vegan"] }, TestQuiz.Option("kelp")));
        var picker = CreatePicker(catalog: catalog);
        var evidence = Answered(Yes("main/mixed")) with { Diet = "vegan" };

        // Act
        var step = picker.Next(evidence);

        // Assert
        Assert.Null(step.Question);
        Assert.True(GetMain(catalog, evidence).HasYes);
    }

    [Fact]
    public void Next_NoToGroup_NeverAsksItsOptions()
    {
        // Arrange
        var picker = CreatePicker();

        // Act
        var asked = PlayAllNo(picker, Answered(No("main/seafood")));

        // Assert
        Assert.NotEmpty(asked);
        Assert.DoesNotContain("main:fish", asked);
        Assert.DoesNotContain("main:shrimp", asked);
    }

    [Fact]
    public void Next_DontKnowToGroup_NeverAsksItsOptions()
    {
        // Arrange
        var picker = CreatePicker();

        // Act
        var asked = PlayAllNo(picker, Answered(DontKnow("main/seafood")));

        // Assert
        Assert.DoesNotContain("main:fish", asked);
        Assert.DoesNotContain("main:shrimp", asked);
        Assert.DoesNotContain("main/seafood", asked);
    }

    [Fact]
    public void Next_GroupWithOneOption_AsksTheOptionDirectly()
    {
        // Arrange
        var picker = CreatePicker();

        // Act
        var asked = PlayAllNo(picker, new Evidence());

        // Assert
        Assert.Contains("main:tofu", asked);
        Assert.DoesNotContain("main/soy", asked);
    }

    [Fact]
    public void Next_AvoidedIngredientsLeaveOneOption_AsksTheOptionDirectly()
    {
        // Arrange
        var picker = CreatePicker(catalog: MainOnly(Legumes()));
        var evidence = new Evidence { NegativeIngredients = ["chickpeas", "beans"] };

        // Act
        var step = picker.Next(evidence);

        // Assert
        Assert.Equal("main:lentils", step.Question?.Id);
    }

    [Fact]
    public void Next_Vegan_IsNeverAskedAboutAGroupWithNothingForThem()
    {
        // Arrange
        var picker = CreatePicker();

        // Act
        var asked = PlayAllNo(picker, new Evidence { Diet = "vegan" });

        // Assert
        Assert.Contains("main/legumes", asked);
        Assert.DoesNotContain(asked, id => id.Contains("seafood") || id is "main:fish" or "main:shrimp");
    }

    [Theory]
    [InlineData("main/legumes")]
    [InlineData("main/legumes/options")]
    public void Next_LastAnswerWasAboutAGroup_AsksAnotherDimension(string lastId)
    {
        // Arrange
        var catalog = new QuestionCatalog
        {
            Questions =
            [
                Grouped("main", Legumes(), Grains(), Group("roots", TestQuiz.Option("potato"), TestQuiz.Option("carrot"))),
                Grouped("cuisine", Group("asian", TestQuiz.Option("thai"))),
            ],
        };
        var picker = CreatePicker(catalog: catalog);
        var evidence = Answered(
            lastId.EndsWith("options") ? [Yes("main/legumes"), No(lastId)] : [DontKnow(lastId)]);

        // Act
        var step = picker.Next(evidence);

        // Assert
        Assert.Equal("cuisine:thai", step.Question?.Id);
    }

    [Fact]
    public void Calculate_TilesPending_DoesNotCountAsAYesYet()
    {
        // Arrange
        var catalog = MainOnly(Legumes(), Grains());

        // Act
        var main = GetMain(catalog, Answered(Yes("main/legumes")));

        // Assert
        Assert.False(main.HasYes);
        Assert.Equal(1, main.QuestionsAsked);
        Assert.Equal("main/grains", Assert.Single(main.AskableGroups).Id);
        Assert.Empty(main.AskableOptions);
    }

    [Fact]
    public void Next_NoToOneOfTwoGroups_ReportsHalfTheShareOfQuestionsAsked()
    {
        // Arrange
        var picker = CreatePicker(catalog: MainOnly(Legumes(), Grains()));

        // Act
        var step = picker.Next(Answered(No("main/legumes")));

        // Assert
        Assert.Equal(0.25, step.Progress, 9);
    }

    [Theory]
    [InlineData(AnswerValues.Yes, new[] { "lentils" }, true)]
    [InlineData(AnswerValues.Yes, new string[0], true)]
    [InlineData(AnswerValues.No, new string[0], false)]
    [InlineData(AnswerValues.Yes, new[] { "ghost" }, false)]
    [InlineData(AnswerValues.Yes, new[] { "chickpeas" }, false)]
    public void Calculate_TilesAnswered_CountsAYesOnlyWhenAPossibleOptionIsLiked(
        string value, string[] picks, bool expected)
    {
        // Arrange
        var evidence = Answered(Yes("main/legumes"), new QuizAnswer("main/legumes/options", value) { Picks = picks })
            with { NegativeIngredients = ["chickpeas"] };

        // Act
        var main = GetMain(MainOnly(Legumes(), Grains()), evidence);

        // Assert
        Assert.Equal(expected, main.HasYes);
        Assert.Equal(1, main.QuestionsAsked);
        Assert.Equal(0, main.QuestionsAskedAfterYes);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void Next_WholeQuizzesWithGroups_EndWithoutProgressMovingBack(int maxQuestionsFactor)
    {
        // Arrange
        var picker = CreatePicker(new QuizOptions { MaxQuestions = 4 * maxQuestionsFactor, QuestionsAfterYes = 2 });
        var quizzes = new List<(List<double> Progress, AskedQuestion? Last)>();

        // Act
        for (var seed = 0; seed < 500; seed++)
        {
            var random = new Random(seed);
            var evidence = new Evidence
            {
                Diet = seed % 3 == 0 ? "vegan" : null,
                NegativeIngredients = seed % 5 == 0 ? ["lentils", "thai"] : [],
            };
            var progress = new List<double>();
            QuizStep step;
            while ((step = picker.Next(evidence, seed)).Question is { } question && progress.Count < 30)
            {
                progress.Add(step.Progress);
                evidence = evidence with { Answers = [.. evidence.Answers, AnswerRandomly(question, random)] };
            }

            progress.Add(step.Progress);
            quizzes.Add((progress, step.Question));
        }

        // Assert
        Assert.All(quizzes, quiz =>
        {
            Assert.Null(quiz.Last);
            Assert.Equal(1, quiz.Progress[^1]);
            Assert.Equal(quiz.Progress.Order(), quiz.Progress);
        });
    }

    private static QuizAnswer AnswerRandomly(AskedQuestion question, Random random)
    {
        string[] values = question.Options is null
            ? [AnswerValues.Yes, AnswerValues.No, AnswerValues.DontKnow]
            : [AnswerValues.Yes, AnswerValues.No];
        var picks = question.Options?.Where(_ => random.Next(3) == 0).Select(o => o.Id).ToArray() ?? [];

        return new QuizAnswer(question.Id, values[random.Next(values.Length)]) { Picks = picks };
    }
}

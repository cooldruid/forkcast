using Forkcast.Domain.Questions;

namespace Forkcast.Domain.Tests.Questions;

public class AnswerResolverTests
{
    private readonly AnswerResolver _resolver = new(
        new QuestionCatalog
        {
            Questions =
            [
                CreateQuestion("format", 3, 2, "soup", "stew", "salad"),
                CreateQuestion("main", 2, 3, "tofu", "mushrooms"),
                CreateQuestion("time", 1, 1, "quick"),
            ],
        },
        new Random(42));

    private static Question CreateQuestion(string id, int queryPosition, int dropOrder, params string[] options) =>
        new()
        {
            Id = id,
            Text = id,
            QueryPosition = queryPosition,
            DropOrder = dropOrder,
            Options = [.. options.Select(o => new AnswerOption { Id = o, Label = $"Label {o}", Terms = [o] })],
        };

    [Fact]
    public void Resolve_NothingAnswered_PicksTwoMostImportantQuestions()
    {
        // Arrange
        var answers = new Answers();

        // Act
        var resolved = _resolver.Resolve(answers);

        // Assert
        Assert.Equal(["main", "format"], resolved.RandomPicks.Select(p => p.QuestionId));
    }

    [Fact]
    public void Resolve_NothingAnswered_AppliesPicksToSelectionsAndReportsLabels()
    {
        // Arrange
        var answers = new Answers();

        // Act
        var resolved = _resolver.Resolve(answers);

        // Assert
        Assert.Equal(2, resolved.Answers.Selections.Count);
        Assert.All(resolved.RandomPicks, pick =>
        {
            Assert.Equal(pick.OptionId, resolved.Answers.Selections[pick.QuestionId]);
            Assert.Equal($"Label {pick.OptionId}", pick.Label);
        });
    }

    [Fact]
    public void Resolve_NothingAnsweredRepeatedly_ReturnsDifferentPicks()
    {
        // Arrange
        var answers = new Answers();

        // Act
        var picks = Enumerable.Range(0, 50)
            .Select(_ => string.Join(',', _resolver.Resolve(answers).RandomPicks.Select(p => p.OptionId)))
            .ToHashSet();

        // Assert
        Assert.True(picks.Count > 1);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("gone")]
    public void Resolve_OnlyNullOrUnknownSelections_PicksRandomly(string? optionId)
    {
        // Arrange
        var answers = new Answers { Selections = new Dictionary<string, string?> { ["main"] = optionId } };

        // Act
        var resolved = _resolver.Resolve(answers);

        // Assert
        Assert.Equal(["main", "format"], resolved.RandomPicks.Select(p => p.QuestionId));
    }

    [Fact]
    public void Resolve_OneQuestionAnswered_ReturnsAnswersUnchanged()
    {
        // Arrange
        var answers = new Answers { Selections = new Dictionary<string, string?> { ["time"] = "quick" } };

        // Act
        var resolved = _resolver.Resolve(answers);

        // Assert
        Assert.Same(answers, resolved.Answers);
        Assert.Empty(resolved.RandomPicks);
    }

    [Fact]
    public void Resolve_PositiveIngredientOnly_ReturnsAnswersUnchanged()
    {
        // Arrange
        var answers = new Answers { PositiveIngredients = ["spinach"] };

        // Act
        var resolved = _resolver.Resolve(answers);

        // Assert
        Assert.Same(answers, resolved.Answers);
        Assert.Empty(resolved.RandomPicks);
    }

    [Fact]
    public void Resolve_BlankPositiveIngredientOnly_PicksRandomly()
    {
        // Arrange
        var answers = new Answers { PositiveIngredients = [" "] };

        // Act
        var resolved = _resolver.Resolve(answers);

        // Assert
        Assert.Equal(2, resolved.RandomPicks.Count);
    }

    [Theory]
    [InlineData("Mushroom")]
    [InlineData("wild mushrooms")]
    public void Resolve_NegativeIngredientMatchesOption_NeverPicksIt(string negative)
    {
        // Arrange
        var answers = new Answers { NegativeIngredients = [negative] };

        // Act
        var mains = Enumerable.Range(0, 50)
            .Select(_ => _resolver.Resolve(answers).Answers.Selections["main"])
            .ToList();

        // Assert
        Assert.All(mains, main => Assert.Equal("tofu", main));
    }

    [Fact]
    public void Resolve_AllOptionsOfQuestionExcluded_UsesNextQuestion()
    {
        // Arrange
        var answers = new Answers { NegativeIngredients = ["tofu", "mushrooms"] };

        // Act
        var resolved = _resolver.Resolve(answers);

        // Assert
        Assert.Equal(["format", "time"], resolved.RandomPicks.Select(p => p.QuestionId));
    }

    [Fact]
    public void Resolve_NegativeIngredients_KeepsThemInResult()
    {
        // Arrange
        var answers = new Answers { NegativeIngredients = ["tofu"] };

        // Act
        var resolved = _resolver.Resolve(answers);

        // Assert
        Assert.Equal(["tofu"], resolved.Answers.NegativeIngredients);
    }

    [Fact]
    public void Resolve_PreviouslyPickedAnswersResent_KeepsThemUnchanged()
    {
        // Arrange
        var answers = _resolver.Resolve(new Answers()).Answers;

        // Act
        var resolved = _resolver.Resolve(answers);

        // Assert
        Assert.Same(answers, resolved.Answers);
        Assert.Empty(resolved.RandomPicks);
    }
}

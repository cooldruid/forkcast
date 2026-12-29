using Forkcast.Domain.Quiz;
using static Forkcast.Domain.Tests.Quiz.GroupedQuiz;

namespace Forkcast.Domain.Tests.Quiz;

public class AnswerExpanderTests
{
    private static IEnumerable<string> Expand(params QuizAnswer[] answers) =>
        AnswerExpander.Expand(Catalog, answers).Select(a => $"{a.QuestionId} {a.Value}");

    [Fact]
    public void Expand_PicksOnTiles_PickedAreYesAndTheRestNo()
    {
        // Arrange
        QuizAnswer[] answers = [Yes("main/legumes"), Yes("main/legumes/options", "lentils", "beans")];

        // Act
        var expanded = Expand(answers);

        // Assert
        Assert.Equal(["main:chickpeas no", "main:lentils yes", "main:beans yes"], expanded);
    }

    [Theory]
    [InlineData(AnswerValues.Yes)]
    [InlineData(AnswerValues.No)]
    public void Expand_TilesWithoutPicks_GivesEveryOptionTheTilesValue(string value)
    {
        // Arrange
        QuizAnswer[] answers = [Yes("main/legumes"), new("main/legumes/options", value)];

        // Act
        var expanded = Expand(answers);

        // Assert
        Assert.Equal([$"main:chickpeas {value}", $"main:lentils {value}", $"main:beans {value}"], expanded);
    }

    [Fact]
    public void Expand_PicksUnknown_EveryOptionIsNo()
    {
        // Arrange
        QuizAnswer[] answers = [Yes("main/legumes"), Yes("main/legumes/options", "ghost")];

        // Act
        var expanded = Expand(answers);

        // Assert
        Assert.Equal(["main:chickpeas no", "main:lentils no", "main:beans no"], expanded);
    }

    [Fact]
    public void Expand_GroupYesWithoutTiles_EveryOptionIsYes()
    {
        // Arrange
        QuizAnswer[] answers = [Yes("main/legumes")];

        // Act
        var expanded = Expand(answers);

        // Assert
        Assert.Equal(["main:chickpeas yes", "main:lentils yes", "main:beans yes"], expanded);
    }

    [Fact]
    public void Expand_DontKnowToGroupAndTilesWithoutGroupYes_GivesNothing()
    {
        // Arrange
        QuizAnswer[] answers =
            [DontKnow("main/legumes"), Yes("main/legumes/options", "lentils"), Yes("main/seafood/options")];

        // Act
        var expanded = Expand(answers);

        // Assert
        Assert.Empty(expanded);
    }
}

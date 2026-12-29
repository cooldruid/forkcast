using Forkcast.Domain.Questions;
using Forkcast.Domain.Selection;
using Forkcast.Domain.Tests.Quiz;

namespace Forkcast.Domain.Tests.Selection;

public class CandidateValidatorTests
{
    private readonly CandidateValidator _validator = new(new QuestionCatalog
    {
        Questions =
        [
            CreateQuestion("format", CreateOption("stew", "stew"), CreateOption("sandwich", "sandwich", "wrap")),
            CreateQuestion("main", CreateOption("lentils", "lentils")),
            CreateQuestion("time", CreateOption("quick", "quick", "30 minute") with { MaxMinutes = 30 }),
        ],
    });

    private static Question CreateQuestion(string id, params AnswerOption[] options) =>
        new() { Id = id, QueryPosition = 1, DropOrder = 1, Options = options };

    private static AnswerOption CreateOption(string id, params string[] terms) =>
        new() { Id = id, Label = id, Terms = terms };

    private static Dictionary<string, string?> Select(params (string Question, string? Option)[] selections) =>
        selections.ToDictionary(s => s.Question, s => s.Option);

    [Theory]
    [InlineData("Red Lentil Soup", true)]
    [InlineData("LENTILS with rice", true)]
    [InlineData("Hearty Stew", true)]
    [InlineData("Stewed Cabbage", true)]
    [InlineData("Chocolate Cake", false)]
    [InlineData("Vegan Chocolate Cake", false)]
    [InlineData("Quick Chocolate Cake", false)]
    public void IsValid_TitleAgainstAnswers_MatchesAnyKeyTerm(string title, bool expected)
    {
        // Arrange
        var candidate = Candidates.Create(title);
        var answers = new Answers { Selections = Select(("main", "lentils"), ("format", "stew")) };

        // Act
        var isValid = _validator.IsValid(candidate, answers);

        // Assert
        Assert.Equal(expected, isValid);
    }

    [Theory]
    [InlineData("Potato Gratin", "potatoes")]
    [InlineData("Summer Berry Bowl", "berries")]
    [InlineData("Oat Cookie", "cookies")]
    [InlineData("Jalapeño Poppers", "jalapeno")]
    [InlineData("Loaded Sandwiches", "sandwich")]
    [InlineData("Shepherd's Pie with Peas", "pea")]
    public void IsValid_TitleWithPluralOrAccentVariant_Matches(string title, string wanted)
    {
        // Arrange
        var candidate = Candidates.Create(title);
        var answers = new Answers { PositiveIngredients = [wanted] };

        // Act
        var isValid = _validator.IsValid(candidate, answers);

        // Assert
        Assert.True(isValid);
    }

    [Fact]
    public void IsValid_ShortTermInsideLongerWord_DoesNotMatch()
    {
        // Arrange
        var candidate = Candidates.Create("Peanut Noodles");
        var answers = new Answers { PositiveIngredients = ["pea"] };

        // Act
        var isValid = _validator.IsValid(candidate, answers);

        // Assert
        Assert.False(isValid);
    }

    [Theory]
    [InlineData("Lentil", "x", "x")]
    [InlineData("x", "Stews", "x")]
    [InlineData("x", "x", "red lentils")]
    public void IsValid_OnlyMetadataContainsTerm_ReturnsTrue(string cuisine, string category, string keyword)
    {
        // Arrange
        var candidate = Candidates.Create("Dal Tadka") with
        {
            Cuisine = [cuisine],
            Category = [category],
            Keywords = [keyword],
        };
        var answers = new Answers { Selections = Select(("main", "lentils"), ("format", "stew")) };

        // Act
        var isValid = _validator.IsValid(candidate, answers);

        // Assert
        Assert.True(isValid);
    }

    [Fact]
    public void IsValid_AlternativeTermInTitle_ReturnsTrue()
    {
        // Arrange
        var candidate = Candidates.Create("Hummus Wrap");
        var answers = new Answers { Selections = Select(("format", "sandwich")) };

        // Act
        var isValid = _validator.IsValid(candidate, answers);

        // Assert
        Assert.True(isValid);
    }

    [Fact]
    public void IsValid_WantedIngredientOnlyInIngredients_ReturnsTrue()
    {
        // Arrange
        var candidate = Candidates.Create("Green Curry") with { Ingredients = ["200 g spinach"] };
        var answers = new Answers { PositiveIngredients = ["spinach"] };

        // Act
        var isValid = _validator.IsValid(candidate, answers);

        // Assert
        Assert.True(isValid);
    }

    [Fact]
    public void IsValid_NoKeyTerms_SkipsRelevance()
    {
        // Arrange
        var candidate = Candidates.Create("Anything");
        var answers = new Answers { Selections = Select(("time", "quick")) };

        // Act
        var isValid = _validator.IsValid(candidate, answers);

        // Assert
        Assert.True(isValid);
    }

    [Theory]
    [InlineData(29, true)]
    [InlineData(30, true)]
    [InlineData(31, false)]
    public void IsValid_QuickSelected_RejectsOnlyLongerTimes(int minutes, bool expected)
    {
        // Arrange
        var candidate = Candidates.Create("Lentil Stew") with { TotalTime = TimeSpan.FromMinutes(minutes) };
        var answers = new Answers { Selections = Select(("time", "quick"), ("main", "lentils"), ("format", "stew")) };

        // Act
        var isValid = _validator.IsValid(candidate, answers);

        // Assert
        Assert.Equal(expected, isValid);
    }

    [Fact]
    public void IsValid_QuickSelectedWithMissingTime_ReturnsTrue()
    {
        // Arrange
        var candidate = Candidates.Create("Lentil Stew");
        var answers = new Answers { Selections = Select(("time", "quick"), ("main", "lentils"), ("format", "stew")) };

        // Act
        var isValid = _validator.IsValid(candidate, answers);

        // Assert
        Assert.True(isValid);
    }

    [Fact]
    public void IsValid_LongTimeWithoutTimeAnswer_ReturnsTrue()
    {
        // Arrange
        var candidate = Candidates.Create("Lentil Stew") with { TotalTime = TimeSpan.FromHours(5) };
        var answers = new Answers { Selections = Select(("main", "lentils"), ("format", "stew")) };

        // Act
        var isValid = _validator.IsValid(candidate, answers);

        // Assert
        Assert.True(isValid);
    }

    [Theory]
    [InlineData("mushroom")]
    [InlineData("MUSHROOMS")]
    [InlineData("button mushroom")]
    [InlineData("shroom")]
    public void IsValid_NegativeIngredientInIngredients_ReturnsFalse(string negative)
    {
        // Arrange
        var candidate = Candidates.Create("Lentil Stew") with { Ingredients = ["1 carrot", "200 g Button Mushrooms, sliced"] };
        var answers = new Answers { Selections = Select(("main", "lentils"), ("format", "stew")), NegativeIngredients = [negative] };

        // Act
        var isValid = _validator.IsValid(candidate, answers);

        // Assert
        Assert.False(isValid);
    }

    [Fact]
    public void IsValid_PluralNegativeAndSingularIngredient_ReturnsFalse()
    {
        // Arrange
        var candidate = Candidates.Create("Lentil Stew") with { Ingredients = ["1 onion, diced"] };
        var answers = new Answers { Selections = Select(("main", "lentils"), ("format", "stew")), NegativeIngredients = ["onions"] };

        // Act
        var isValid = _validator.IsValid(candidate, answers);

        // Assert
        Assert.False(isValid);
    }

    [Fact]
    public void IsValid_NegativeNotInIngredients_ReturnsTrue()
    {
        // Arrange
        var candidate = Candidates.Create("Lentil Stew") with { Ingredients = ["1 carrot"] };
        var answers = new Answers { Selections = Select(("main", "lentils"), ("format", "stew")), NegativeIngredients = ["onion", " "] };

        // Act
        var isValid = _validator.IsValid(candidate, answers);

        // Assert
        Assert.True(isValid);
    }

    [Fact]
    public void IsValid_NegativeIngredientWithMissingIngredients_ReturnsTrue()
    {
        // Arrange
        var candidate = Candidates.Create("Lentil Stew");
        var answers = new Answers { Selections = Select(("main", "lentils"), ("format", "stew")), NegativeIngredients = ["onion"] };

        // Act
        var isValid = _validator.IsValid(candidate, answers);

        // Assert
        Assert.True(isValid);
    }

    [Fact]
    public void IsValid_NegativeIngredientOnlyInTitle_ReturnsFalse()
    {
        // Arrange
        var candidate = Candidates.Create("Mushroom Lentil Stew");
        var answers = new Answers { Selections = Select(("main", "lentils")), NegativeIngredients = ["mushrooms"] };

        // Act
        var isValid = _validator.IsValid(candidate, answers);

        // Assert
        Assert.False(isValid);
    }

    [Theory]
    [InlineData("Lentil Stew", false)]
    [InlineData("Lentil Wrap", true)]
    public void IsValid_OptionAnsweredNo_RejectsCandidatesMatchingIt(string title, bool expected)
    {
        // Arrange
        var candidate = Candidates.Create(title);
        var answers = new Answers { Selections = Select(("main", "lentils")), RejectedOptions = ["format:stew"] };

        // Act
        var isValid = _validator.IsValid(candidate, answers);

        // Assert
        Assert.Equal(expected, isValid);
    }

    [Fact]
    public void GetRejection_ValidCandidate_ReturnsNull()
    {
        // Arrange
        var candidate = Candidates.Create("Lentil Stew");
        var answers = new Answers { Selections = Select(("main", "lentils")) };

        // Act
        var rejection = _validator.GetRejection(candidate, answers);

        // Assert
        Assert.Null(rejection);
    }

    [Fact]
    public void GetRejection_IrrelevantTitle_NamesTheMissingTerms()
    {
        // Arrange
        var candidate = Candidates.Create("Chocolate Cake");
        var answers = new Answers { Selections = Select(("main", "lentils"), ("format", "sandwich")) };

        // Act
        var rejection = _validator.GetRejection(candidate, answers);

        // Assert
        Assert.Equal("Mentions none of: sandwich, wrap, lentils.", rejection);
    }

    [Fact]
    public void GetRejection_TooSlow_ReportsTimeAndLimit()
    {
        // Arrange
        var candidate = Candidates.Create("Lentil Stew") with { TotalTime = TimeSpan.FromMinutes(45) };
        var answers = new Answers { Selections = Select(("main", "lentils"), ("time", "quick")) };

        // Act
        var rejection = _validator.GetRejection(candidate, answers);

        // Assert
        Assert.Equal("Takes 45 min, the limit is 30.", rejection);
    }

    [Fact]
    public void GetRejection_AvoidedIngredient_NamesIt()
    {
        // Arrange
        var candidate = Candidates.Create("Lentil Stew") with { Ingredients = ["1 stick celery"] };
        var answers = new Answers { Selections = Select(("main", "lentils")), NegativeIngredients = ["celery"] };

        // Act
        var rejection = _validator.GetRejection(candidate, answers);

        // Assert
        Assert.Equal("Mentions avoided ingredient \"celery\".", rejection);
    }

    [Theory]
    [InlineData("fish", "2 salmon fillets", "Mentions \"salmon\", covered by avoided ingredient \"fish\".")]
    [InlineData("Pork", "100 g diced ham", "Mentions \"ham\", covered by avoided ingredient \"Pork\".")]
    [InlineData("pork", "4 sausages", "Mentions \"sausage\", covered by avoided ingredient \"pork\".")]
    [InlineData("nut", "a handful of cashews", "Mentions \"cashew\", covered by avoided ingredient \"nut\".")]
    [InlineData("pork", "2 hamburger buns", null)]
    [InlineData("lentil", "2 salmon fillets", null)]
    public void GetRejection_AvoidedKind_RejectsCoveredWholeWords(string typed, string ingredient, string? expected)
    {
        // Arrange
        var validator = new CandidateValidator(new QuestionCatalog
        {
            Questions = [],
            AlsoAvoided = new Dictionary<string, IReadOnlyList<string>>
            {
                ["fish"] = ["salmon"],
                ["pork"] = ["ham", "sausage"],
                ["nuts"] = ["cashew"],
            },
        });
        var candidate = Candidates.Create("Dinner") with { Ingredients = [ingredient] };
        var answers = new Answers { NegativeIngredients = [typed] };

        // Act
        var rejection = validator.GetRejection(candidate, answers);

        // Assert
        Assert.Equal(expected, rejection);
    }

    [Theory]
    [InlineData("2 salmon fillets", null)]
    [InlineData("1 tin of tuna", "Mentions \"tuna\", covered by avoided ingredient \"fish\".")]
    public void GetRejection_WantedIngredientOfAvoidedKind_RejectsOnlyTheRest(string ingredient, string? expected)
    {
        // Arrange
        var validator = new CandidateValidator(new QuestionCatalog
        {
            Questions = [],
            AlsoAvoided = new Dictionary<string, IReadOnlyList<string>> { ["fish"] = ["salmon", "tuna"] },
        });
        var candidate = Candidates.Create("Salmon Dinner") with { Ingredients = [ingredient] };
        var answers = new Answers { PositiveIngredients = ["salmon"], NegativeIngredients = ["fish"] };

        // Act
        var rejection = validator.GetRejection(candidate, answers);

        // Assert
        Assert.Equal(expected, rejection);
    }

    [Theory]
    [InlineData("Chickpea and lentils stew")]
    [InlineData("Lentil stew with chickpeas and shrimp")]
    public void IsValid_RecipeNamingAnUntappedOptionOrRefusedGroup_Stays(string title)
    {
        // Arrange
        var validator = new CandidateValidator(GroupedQuiz.Catalog);
        var evidence = GroupedQuiz.Answered(
            GroupedQuiz.Yes("main/legumes"),
            GroupedQuiz.Yes("main/legumes/options", "lentils"),
            GroupedQuiz.No("main/seafood"));
        var selections = GroupedQuiz.Catalog.GetOptionQuestions()
            .Where(q => q.Id == "main:lentils")
            .ToDictionary(q => q.Dimension.Id, q => q.Option);
        var candidate = Candidates.Create(title) with { Ingredients = ["chickpeas", "lentils"] };

        // Act
        var rejection = validator.GetRejection(candidate, evidence.ToAnswers(selections));

        // Assert
        Assert.Null(rejection);
    }
}

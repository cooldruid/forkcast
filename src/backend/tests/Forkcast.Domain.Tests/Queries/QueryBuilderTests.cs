using Forkcast.Domain.Queries;
using Forkcast.Domain.Questions;

namespace Forkcast.Domain.Tests.Queries;

public class QueryBuilderTests
{
    private static readonly QuestionCatalog Catalog = new()
    {
        Questions =
        [
            CreateQuestion("format", 4, 3, CreateOption("stew", "stew")),
            CreateQuestion("cuisine", 3, 2, CreateOption("indian", "indian")),
            CreateQuestion("main", 2, 4, CreateOption("lentils", "lentils"), CreateOption("tofu", "tofu")),
            CreateQuestion("time", 1, 1, CreateOption("quick", "quick", "30 minute")),
        ],
    };

    private readonly QueryBuilder _builder = new(Catalog);

    private static Question CreateQuestion(string id, int queryPosition, int dropOrder, params AnswerOption[] options) =>
        new()
        {
            Id = id,
            Text = id,
            QueryPosition = queryPosition,
            DropOrder = dropOrder,
            Options = options,
        };

    private static AnswerOption CreateOption(string id, params string[] terms) =>
        new() { Id = id, Label = id, Terms = terms };

    private static Dictionary<string, string?> Select(params (string Question, string? Option)[] selections) =>
        selections.ToDictionary(s => s.Question, s => s.Option);

    [Fact]
    public void Build_AllQuestionsAnswered_StartsWithFullQueryInQueryOrder()
    {
        // Arrange
        var answers = new Answers { Selections = Select(("time", "quick"), ("main", "lentils"), ("cuisine", "indian"), ("format", "stew")) };

        // Act
        var plan = _builder.Build(answers);

        // Assert
        Assert.Equal("quick lentils indian stew recipe", plan.Variants[0]);
    }

    [Fact]
    public void Build_NullOrMissingSelections_DropsUnsureAnswers()
    {
        // Arrange
        var answers = new Answers { Selections = Select(("time", null), ("main", "lentils")) };

        // Act
        var plan = _builder.Build(answers);

        // Assert
        Assert.Equal(["lentils recipe"], plan.Variants);
        Assert.Empty(plan.Fallbacks);
    }

    [Fact]
    public void Build_UnknownQuestionOrOption_TreatsItAsUnsure()
    {
        // Arrange
        var answers = new Answers { Selections = Select(("mood", "cozy"), ("cuisine", "martian"), ("format", "stew")) };

        // Act
        var plan = _builder.Build(answers);

        // Assert
        Assert.Equal(["stew recipe"], plan.Variants);
    }

    [Fact]
    public void Build_NothingAnswered_ReturnsGenericQueryWithoutFallbacks()
    {
        // Arrange
        var answers = new Answers();

        // Act
        var plan = _builder.Build(answers);

        // Assert
        Assert.Equal(["recipe"], plan.Variants);
        Assert.Empty(plan.Fallbacks);
    }

    [Fact]
    public void Build_NegativeIngredients_NeverAppearInAnyQuery()
    {
        // Arrange
        var answers = new Answers
        {
            Selections = Select(("time", "quick"), ("main", "lentils"), ("cuisine", "indian"), ("format", "stew")),
            PositiveIngredients = ["spinach"],
            NegativeIngredients = ["mushroom", "olives"],
        };

        // Act
        var plan = _builder.Build(answers);

        // Assert
        Assert.All(plan.Variants.Concat(plan.Fallbacks), query =>
        {
            Assert.DoesNotContain("mushroom", query);
            Assert.DoesNotContain("olives", query);
        });
    }

    [Fact]
    public void Build_IngredientBothPositiveAndNegative_ExcludesIt()
    {
        // Arrange
        var answers = new Answers
        {
            Selections = Select(("format", "stew")),
            PositiveIngredients = ["Spinach", "carrot"],
            NegativeIngredients = [" spinach "],
        };

        // Act
        var plan = _builder.Build(answers);

        // Assert
        Assert.Equal("stew carrot recipe", plan.Variants[0]);
    }

    [Fact]
    public void Build_FourPositiveIngredients_UsesAtMostTwoPerQueryAndSwapsTheRestIn()
    {
        // Arrange
        var answers = new Answers
        {
            Selections = Select(("format", "stew")),
            PositiveIngredients = ["spinach", "carrot", "lentils", "potato"],
        };

        // Act
        var plan = _builder.Build(answers);

        // Assert
        Assert.Equal(
            ["stew spinach carrot recipe", "stew spinach lentils recipe", "stew spinach potato recipe"],
            plan.Variants);
        Assert.Equal(["spinach carrot recipe"], plan.Fallbacks);
    }

    [Fact]
    public void Build_BlankAndUntidyIngredients_IgnoresBlanksAndCollapsesWhitespace()
    {
        // Arrange
        var answers = new Answers
        {
            Selections = Select(("format", "stew")),
            PositiveIngredients = ["  ", " red   lentils "],
        };

        // Act
        var plan = _builder.Build(answers);

        // Assert
        Assert.Equal("stew red lentils recipe", plan.Variants[0]);
    }

    [Fact]
    public void Build_IngredientEqualsSelectedTerm_DoesNotRepeatIt()
    {
        // Arrange
        var answers = new Answers
        {
            Selections = Select(("main", "tofu")),
            PositiveIngredients = ["Tofu"],
        };

        // Act
        var plan = _builder.Build(answers);

        // Assert
        Assert.Equal("tofu recipe", plan.Variants[0]);
    }

    [Fact]
    public void Build_OptionWithAlternativeTerm_AddsVariantWithAlternative()
    {
        // Arrange
        var answers = new Answers { Selections = Select(("time", "quick"), ("format", "stew")) };

        // Act
        var plan = _builder.Build(answers);

        // Assert
        Assert.Equal(["quick stew recipe", "30 minute stew recipe", "stew recipe"], plan.Variants);
    }

    [Fact]
    public void Build_SeveralAnswers_DropsOneTermPerVariantLeastImportantFirst()
    {
        // Arrange
        var answers = new Answers { Selections = Select(("main", "lentils"), ("cuisine", "indian"), ("format", "stew")) };

        // Act
        var plan = _builder.Build(answers);

        // Assert
        Assert.Equal(
            ["lentils indian stew recipe", "lentils stew recipe", "lentils indian recipe"],
            plan.Variants);
    }

    [Fact]
    public void Build_ManyPossibleVariants_ReturnsDistinctVariantsUpToLimit()
    {
        // Arrange
        var answers = new Answers
        {
            Selections = Select(("time", "quick"), ("main", "lentils"), ("cuisine", "indian"), ("format", "stew")),
            PositiveIngredients = ["spinach", "carrot", "lentils", "potato", "peas", "kale"],
        };

        // Act
        var plan = _builder.Build(answers);

        // Assert
        Assert.Equal(QueryBuilder.MaxVariants, plan.Variants.Count);
        Assert.Equal(plan.Variants.Count, plan.Variants.Distinct().Count());
    }

    [Fact]
    public void Build_AllQuestionsAnswered_LadderDropsTimeThenCuisineThenFormat()
    {
        // Arrange
        var answers = new Answers
        {
            Selections = Select(("time", "quick"), ("main", "lentils"), ("cuisine", "indian"), ("format", "stew")),
            PositiveIngredients = ["a", "b", "c", "d", "e"],
        };

        // Act
        var plan = _builder.Build(answers);

        // Assert
        Assert.Equal(
            [
                "lentils indian stew a b recipe",
                "lentils stew a b recipe",
                "lentils a b recipe",
                "a b recipe",
            ],
            plan.Fallbacks);
    }

    [Fact]
    public void Build_NoIngredients_LadderKeepsMostImportantTerm()
    {
        // Arrange
        var answers = new Answers { Selections = Select(("time", "quick"), ("main", "lentils"), ("cuisine", "indian"), ("format", "stew")) };

        // Act
        var plan = _builder.Build(answers);

        // Assert
        Assert.Equal("lentils recipe", plan.Fallbacks[^1]);
        Assert.DoesNotContain("recipe", plan.Fallbacks);
    }

    [Fact]
    public void Build_FallbackAlreadyAVariant_IsNotRepeated()
    {
        // Arrange
        var answers = new Answers { Selections = Select(("time", "quick"), ("main", "lentils"), ("cuisine", "indian"), ("format", "stew")) };

        // Act
        var plan = _builder.Build(answers);

        // Assert
        Assert.Empty(plan.Fallbacks.Intersect(plan.Variants));
    }

    [Fact]
    public void Build_CatalogWithBaseTerms_StartsEveryVariantAndFallbackWithThem()
    {
        // Arrange
        var builder = new QueryBuilder(Catalog with { BaseTerms = ["vegan"] });
        var answers = new Answers { Selections = Select(("time", "quick"), ("main", "lentils"), ("cuisine", "indian"), ("format", "stew")) };

        // Act
        var plan = builder.Build(answers);

        // Assert
        Assert.All(plan.Variants.Concat(plan.Fallbacks), query => Assert.StartsWith("vegan ", query));
        Assert.Equal("vegan quick lentils indian stew recipe", plan.Variants[0]);
        Assert.Equal("vegan lentils recipe", plan.Fallbacks[^1]);
    }

    [Fact]
    public void Build_BaseTermsWithNothingAnswered_UsesOnlyBaseTerms()
    {
        // Arrange
        var builder = new QueryBuilder(Catalog with { BaseTerms = ["vegan"] });
        var answers = new Answers();

        // Act
        var plan = builder.Build(answers);

        // Assert
        Assert.Equal(["vegan recipe"], plan.Variants);
    }

    [Fact]
    public void Build_IngredientEqualsBaseTerm_DoesNotRepeatIt()
    {
        // Arrange
        var builder = new QueryBuilder(Catalog with { BaseTerms = ["vegan"] });
        var answers = new Answers { PositiveIngredients = ["Vegan", "spinach"] };

        // Act
        var plan = builder.Build(answers);

        // Assert
        Assert.Equal("vegan spinach recipe", plan.Variants[0]);
    }
}

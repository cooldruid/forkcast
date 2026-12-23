using Forkcast.Domain.Queries;
using Forkcast.Domain.Questions;
using Forkcast.Domain.Quiz;
using Forkcast.Domain.Tests.Quiz;

namespace Forkcast.Domain.Tests.Queries;

public class QueryPlannerTests
{
    private static readonly QuizOptions Options = new() { QueriesPerBatch = 3 };

    private static QueryPlanner CreatePlanner(QuizOptions? options = null, QuestionCatalog? catalog = null)
    {
        catalog ??= TestQuiz.Catalog;
        return new QueryPlanner(catalog, new QueryBuilder(catalog), options ?? Options);
    }

    private static TasteBelief Uniform(QuestionCatalog? catalog = null) => TestBeliefs.Create(catalog ?? TestQuiz.Catalog);

    private static Question Dimension(string id, int position, int options, double? anyPrior = 1) => new()
    {
        Id = id,
        QueryPosition = position,
        DropOrder = position,
        AnyPrior = anyPrior,
        Options = [.. Enumerable.Range(0, options).Select(i => TestQuiz.Option($"{id}{i}"))],
    };

    private static QuestionCatalog LargeCatalog() => new()
    {
        Questions =
        [
            Dimension("format", 3, 5),
            Dimension("cuisine", 2, 5),
            Dimension("main", 1, 5),
            new Question
            {
                Id = "time",
                QueryPosition = 0,
                DropOrder = 0,
                AnyPrior = 1,
                Options = [new AnswerOption { Id = "quick", Label = "Quick", Terms = ["quick"], MaxMinutes = 30 }],
            },
        ],
    };

    private static QuestionCatalog HandheldCatalog() => new QuestionCatalog
    {
        Questions =
        [
            new Question
            {
                Id = "format",
                QueryPosition = 2,
                DropOrder = 2,
                Options =
                [
                    TestQuiz.Option("sandwich", new() { ["handheld"] = 1 }),
                    TestQuiz.Option("soup", new() { ["handheld"] = 0 }),
                ],
            },
            new Question
            {
                Id = "cuisine",
                QueryPosition = 1,
                DropOrder = 1,
                Options =
                [
                    TestQuiz.Option("mexican", new() { ["handheld"] = 0.8 }),
                    TestQuiz.Option("thai", new() { ["handheld"] = 0.1 }),
                ],
            },
        ],
        TraitQuestions = [new TraitQuestion { Id = "handheld", Text = "Handheld?", Trait = "handheld" }],
    };

    private static Dictionary<string, double[]> Peaked(params string[] ids) =>
        ids.ToDictionary(id => id, _ => new double[] { 10, 9, 8, 1, 1, 1 });

    [Fact]
    public void Plan_SameSeedAndRound_ReturnsSameQueries()
    {
        // Arrange
        var planner = CreatePlanner();

        // Act
        var first = planner.Plan(Uniform(), new Evidence(), [], 42, 3);
        var second = planner.Plan(Uniform(), new Evidence(), [], 42, 3);

        // Assert
        Assert.Equal(first.Queries.Select(q => q.Text), second.Queries.Select(q => q.Text));
        Assert.Equal(first.Queries.Select(q => q.Weight), second.Queries.Select(q => q.Weight));
    }

    [Fact]
    public void Plan_FlatBelief_SeedDecidesTheBestQuery()
    {
        // Arrange
        var catalog = LargeCatalog();
        var planner = CreatePlanner(Options with { QueriesPerBatch = 1 }, catalog);

        // Act
        var firstQueries = Enumerable.Range(0, 20)
            .Select(seed => planner.Plan(Uniform(catalog), new Evidence(), [], seed, 0).Queries[0].Text)
            .ToList();

        // Assert
        Assert.True(firstQueries.Distinct().Count() > 3, string.Join(", ", firstQueries.Distinct()));
    }

    [Fact]
    public void Plan_DifferentRounds_PlansDifferentQueries()
    {
        // Arrange
        var catalog = LargeCatalog();
        var planner = CreatePlanner(catalog: catalog);

        // Act
        var plans = Enumerable.Range(0, 10).Select(round => planner.Plan(Uniform(catalog), new Evidence(), [], 42, round)).ToList();

        // Assert
        Assert.True(plans.Select(p => string.Join('|', p.Queries.Select(q => q.Text))).Distinct().Count() > 1);
        Assert.All(plans, p => Assert.Equal(3, p.Queries.Count));
    }

    [Fact]
    public void Plan_LargeCatalog_NeverPlansMoreThanShortlistSizeCubed()
    {
        // Arrange
        var catalog = LargeCatalog();
        var planner = CreatePlanner(Options with { QueriesPerBatch = 1000 }, catalog);

        // Act
        var plan = planner.Plan(Uniform(catalog), new Evidence(), [], 1, 0);

        // Assert
        Assert.InRange(plan.Queries.Count, 1, 27);
    }

    [Fact]
    public void Plan_LargeCatalog_UsesOnlyTheShortlistedOptions()
    {
        // Arrange
        var catalog = LargeCatalog();
        var planner = CreatePlanner(Options with { QueriesPerBatch = 1000 }, catalog);
        var belief = TestBeliefs.Create(catalog, Peaked("format", "cuisine", "main"));

        // Act
        var plan = planner.Plan(belief, new Evidence(), [], 1, 0);

        // Assert
        string[] shortlisted = ["0", "1", "2"];
        Assert.All(
            plan.Queries.SelectMany(q => q.Selections.Values),
            option => Assert.Contains(option.Id[^1..], shortlisted));
    }

    [Fact]
    public void Plan_OptionWithZeroProbability_IsNeverPlanned()
    {
        // Arrange
        var catalog = LargeCatalog();
        var planner = CreatePlanner(Options with { QueriesPerBatch = 1000 }, catalog);
        var belief = TestBeliefs.Create(catalog, new()
        {
            ["format"] = [0, 0, 0, 0, 1, 0],
            ["cuisine"] = [1, 1, 1, 1, 1, 0],
            ["main"] = [1, 1, 1, 1, 1, 0],
        });

        // Act
        var plan = planner.Plan(belief, new Evidence(), [], 1, 0);

        // Assert
        Assert.All(plan.Queries, q => Assert.Equal("format4", q.Selections["format"].Id));
    }

    [Fact]
    public void Plan_QuickLikeliestTime_IsOnEveryQuery()
    {
        // Arrange
        var catalog = LargeCatalog();
        var planner = CreatePlanner(Options with { QueriesPerBatch = 6 }, catalog);
        var belief = TestBeliefs.Create(catalog, new() { ["time"] = [9, 1] });

        // Act
        var plan = planner.Plan(belief, new Evidence(), [], 1, 0);

        // Assert
        Assert.All(plan.Queries, q => Assert.Equal("quick", q.Selections["time"].Id));
        Assert.All(plan.Queries, q => Assert.Contains("quick", q.Text));
    }

    [Fact]
    public void Plan_QuickNotLikeliest_IsOnNoQuery()
    {
        // Arrange
        var catalog = LargeCatalog();
        var planner = CreatePlanner(Options with { QueriesPerBatch = 6 }, catalog);
        var belief = TestBeliefs.Create(catalog, new() { ["time"] = [3, 7] });

        // Act
        var plan = planner.Plan(belief, new Evidence(), [], 1, 0);

        // Assert
        Assert.All(plan.Queries.Concat(plan.Fallbacks), q => Assert.False(q.Selections.ContainsKey("time")));
    }

    [Fact]
    public void Plan_TraitAnswer_RanksCoherentCombinationAboveIncoherentOne()
    {
        // Arrange
        var catalog = HandheldCatalog();
        var evidence = new Evidence { Answers = [new QuizAnswer("handheld", AnswerValues.Yes)] };
        var planner = CreatePlanner(Options with { QueriesPerBatch = 1 }, catalog);

        // Act
        var plans = Enumerable.Range(0, 10).Select(seed => planner.Plan(Uniform(catalog), evidence, [], seed, 0)).ToList();

        // Assert
        Assert.All(plans, p => Assert.Equal("mexican sandwich recipe", p.Queries[0].Text));
    }

    [Fact]
    public void Plan_NoCombinationReachesMinTerms_KeepsTheOnesWithTheMostTerms()
    {
        // Arrange
        var catalog = new QuestionCatalog { Questions = [Dimension("main", 1, 2)] };
        var options = Options with { MinTerms = 2, QueriesPerBatch = 10 };

        // Act
        var plan = CreatePlanner(options, catalog).Plan(Uniform(catalog), new Evidence(), [], 1, 0);

        // Assert
        Assert.Equal(["main0 recipe", "main1 recipe"], plan.Queries.Select(q => q.Text).Order());
    }

    [Fact]
    public void Plan_OnlyAnyIsPossible_PlansAGenericQuery()
    {
        // Arrange
        var catalog = new QuestionCatalog { Questions = [Dimension("main", 1, 2)] };
        var belief = TestBeliefs.Create(catalog, new() { ["main"] = [0, 0, 1] });

        // Act
        var plan = CreatePlanner(Options with { MinTerms = 1 }, catalog).Plan(belief, new Evidence(), [], 1, 0);

        // Assert
        var query = Assert.Single(plan.Queries);
        Assert.Equal("recipe", query.Text);
        Assert.Empty(query.Selections);
    }

    [Fact]
    public void Plan_PeakedBelief_AlwaysPlansTheTopCombination()
    {
        // Arrange
        var planner = CreatePlanner();
        var belief = TestBeliefs.Create(TestQuiz.Catalog, new()
        {
            ["format"] = [1000, 1, 1],
            ["main"] = [1000, 1, 1],
            ["time"] = [1000, 1],
        });

        // Act
        var plans = Enumerable.Range(0, 20).Select(round => planner.Plan(belief, new Evidence(), [], 7, round)).ToList();

        // Assert
        Assert.All(plans, p => Assert.Equal("quick lentils soup recipe", p.Queries[0].Text));
    }

    [Fact]
    public void Plan_SampledQueries_AreOrderedByWeight()
    {
        // Arrange
        var catalog = LargeCatalog();
        var belief = TestBeliefs.Create(catalog, Peaked("format", "cuisine", "main"));

        // Act
        var plan = CreatePlanner(Options with { QueriesPerBatch = 6 }, catalog).Plan(belief, new Evidence(), [], 5, 0);

        // Assert
        Assert.Equal(plan.Queries.Select(q => q.Weight).OrderDescending(), plan.Queries.Select(q => q.Weight));
    }

    [Fact]
    public void Plan_IdenticalTexts_AreMerged()
    {
        // Arrange
        var catalog = new QuestionCatalog
        {
            Questions =
            [
                new Question
                {
                    Id = "main",
                    QueryPosition = 1,
                    DropOrder = 1,
                    Options = [TestQuiz.Option("beans") with { Id = "black" }, TestQuiz.Option("beans") with { Id = "white" }],
                },
            ],
        };
        var options = new QuizOptions { MinTerms = 1, QueriesPerBatch = 2 };

        // Act
        var plan = CreatePlanner(options, catalog).Plan(Uniform(catalog), new Evidence(), [], 1, 0);

        // Assert
        Assert.Equal("beans recipe", Assert.Single(plan.Queries).Text);
    }

    [Fact]
    public void Plan_AnyDimension_IsLeftOutOfTheText()
    {
        // Arrange
        var options = Options with { MinTerms = 1 };
        var belief = TestBeliefs.Create(TestQuiz.Catalog, new()
        {
            ["format"] = [0, 0, 1],
            ["main"] = [0, 1, 0],
            ["time"] = [0, 1],
        });

        // Act
        var plan = CreatePlanner(options).Plan(belief, new Evidence(), [], 1, 0);

        // Assert
        var query = Assert.Single(plan.Queries);
        Assert.Equal("tofu recipe", query.Text);
        Assert.Equal(["main"], query.Selections.Keys);
    }

    [Fact]
    public void Plan_WantedIngredients_AreAddedToEveryQuery()
    {
        // Arrange
        var evidence = new Evidence { PositiveIngredients = ["spinach"] };

        // Act
        var plan = CreatePlanner().Plan(Uniform(), evidence, [], 1, 0);

        // Assert
        Assert.All(plan.Queries, q => Assert.Contains("spinach", q.Text));
        Assert.All(plan.Queries, q => Assert.Equal(["spinach"], q.Answers.PositiveIngredients));
    }

    [Fact]
    public void Plan_BestCombination_FallbacksFollowDropOrder()
    {
        // Arrange
        var belief = TestBeliefs.Create(TestQuiz.Catalog, new()
        {
            ["format"] = [1000, 1, 1],
            ["main"] = [1000, 1, 1],
            ["time"] = [1000, 1],
        });

        // Act
        var plan = CreatePlanner(Options with { QueriesPerBatch = 1 }).Plan(belief, new Evidence(), [], 1, 0);

        // Assert
        Assert.Equal("quick lentils soup recipe", Assert.Single(plan.Queries).Text);
        Assert.Equal(["lentils soup recipe", "lentils recipe"], plan.Fallbacks.Select(f => f.Text));
        Assert.Equal(["format", "main"], plan.Fallbacks[0].Selections.Keys.Order());
        Assert.Equal(["main"], plan.Fallbacks[1].Selections.Keys);
    }

    [Fact]
    public void Plan_LowerSharpness_PlansLessLikelyCombinationsMoreOften()
    {
        // Arrange
        var belief = TestBeliefs.Create(TestQuiz.Catalog, new()
        {
            ["format"] = [30, 1, 1],
            ["main"] = [30, 30, 1],
        });
        int CountSaladQueries(double sharpness) => Enumerable.Range(0, 100)
            .Select(round => CreatePlanner(Options with { PlanSharpness = sharpness, QueriesPerBatch = 2 }).Plan(belief, new Evidence(), [], 7, round))
            .Sum(p => p.Queries.Count(q => q.Selections.TryGetValue("format", out var format) && format.Id == "salad"));

        // Act
        var sharp = CountSaladQueries(1);
        var flat = CountSaladQueries(0.3);

        // Assert
        Assert.True(flat > sharp, $"flat {flat}, sharp {sharp}");
    }

    [Fact]
    public void Plan_CombinationsTyingWithTheBest_NeverPushTheSeedsPickOffTheFirstPlace()
    {
        // Arrange
        var catalog = new QuestionCatalog { Questions = [Dimension("main", 1, 2, anyPrior: null)] };
        var belief = TestBeliefs.Create(catalog, new() { ["main"] = [0.1 + 0.2, 0.3] });
        var planner = CreatePlanner(Options with { MinTerms = 1, QueriesPerBatch = 2 }, catalog);

        // Act
        var firstQueries = Enumerable.Range(0, 40)
            .Select(seed => planner.Plan(belief, new Evidence(), [], seed, 0).Queries[0].Text)
            .ToList();

        // Assert
        Assert.Equal(["main0 recipe", "main1 recipe"], firstQueries.Distinct().Order());
    }

    [Fact]
    public void Plan_TraitAnswerFromTheCalculator_IsAppliedOnce()
    {
        // Arrange
        var catalog = HandheldCatalog();
        var evidence = new Evidence { Answers = [new QuizAnswer("handheld", AnswerValues.Yes)] };
        var belief = new TasteCalculator(catalog, Options).Calculate(evidence);
        var planner = CreatePlanner(Options with { QueriesPerBatch = 10 }, catalog);

        // Act
        var plan = planner.Plan(belief, evidence, [], 1, 0);

        // Assert
        var mexicanSandwich = Assert.Single(plan.Queries, q => q.Text == "mexican sandwich recipe");
        Assert.Equal(0.82 / 1.92, mexicanSandwich.Weight, 6);
    }

    [Fact]
    public void Plan_TraitUndefinedForACombination_UsesNeutralHalf()
    {
        // Arrange
        var catalog = new QuestionCatalog
        {
            Questions =
            [
                new Question
                {
                    Id = "main",
                    QueryPosition = 1,
                    DropOrder = 1,
                    Options = [TestQuiz.Option("chili", new() { ["spicy"] = 1 }), TestQuiz.Option("rice")],
                },
            ],
            TraitQuestions = [new TraitQuestion { Id = "spicy", Text = "Spicy?", Trait = "spicy" }],
        };
        var evidence = new Evidence { Answers = [new QuizAnswer("spicy", AnswerValues.Yes)] };
        var belief = new TasteCalculator(catalog, Options).Calculate(evidence);
        var planner = CreatePlanner(Options with { MinTerms = 1, QueriesPerBatch = 2 }, catalog);

        // Act
        var plan = planner.Plan(belief, evidence, [], 1, 0);

        // Assert
        var rice = Assert.Single(plan.Queries, q => q.Text == "rice recipe");
        Assert.Equal(0.5 / 1.4, rice.Weight, 6);
    }

    [Fact]
    public void Plan_TimeSelection_DoesNotCountTowardsMinTerms()
    {
        // Arrange
        var catalog = LargeCatalog();
        var belief = TestBeliefs.Create(catalog, new() { ["time"] = [9, 1] });
        var planner = CreatePlanner(Options with { MinTerms = 1, QueriesPerBatch = 1000 }, catalog);

        // Act
        var plan = planner.Plan(belief, new Evidence(), [], 1, 0);

        // Assert
        Assert.All(plan.Queries, q => Assert.Contains(q.Selections.Keys, k => k != "time"));
    }
}

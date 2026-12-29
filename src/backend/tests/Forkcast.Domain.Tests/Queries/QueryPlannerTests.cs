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

    private const int Seeds = 200;

    private static QuestionCatalog DinnerCatalog() => new()
    {
        Questions =
        [
            DinnerQuestion("format", 3, "soup", "sandwich", "pasta", "salad", "stew", "bake", "burger"),
            DinnerQuestion("cuisine", 2, "mexican", "italian", "indian", "thai", "japanese", "chinese"),
            DinnerQuestion("main", 1, "beans", "tofu", "chickpeas", "lentils", "mushrooms", "potatoes", "eggplant"),
        ],
    };

    private static Question DinnerQuestion(string id, int position, params string[] options) => new()
    {
        Id = id,
        QueryPosition = position,
        DropOrder = position,
        AnyPrior = 1,
        Options = [.. options.Select(o => TestQuiz.Option(o))],
    };

    private static QuestionCatalog TraitDinnerCatalog() => new()
    {
        Questions =
        [
            new Question
            {
                Id = "format",
                QueryPosition = 3,
                DropOrder = 3,
                AnyPrior = 1,
                Options =
                [
                    TestQuiz.Option("soup", new() { ["warm"] = 0.95, ["handheld"] = 0 }),
                    TestQuiz.Option("sandwich", new() { ["warm"] = 0.4, ["handheld"] = 1 }),
                    TestQuiz.Option("salad", new() { ["warm"] = 0.1, ["handheld"] = 0.1 }),
                    TestQuiz.Option("platter", new() { ["warm"] = 0.2, ["handheld"] = 0.1 }),
                    TestQuiz.Option("parfait", new() { ["warm"] = 0, ["handheld"] = 0 }),
                    TestQuiz.Option("carpaccio", new() { ["warm"] = 0, ["handheld"] = 0 }),
                ],
            },
            new Question
            {
                Id = "cuisine",
                QueryPosition = 2,
                DropOrder = 2,
                AnyPrior = 1,
                Options =
                [
                    TestQuiz.Option("mexican", new() { ["spicy"] = 0.75, ["handheld"] = 0.8 }),
                    TestQuiz.Option("italian", new() { ["spicy"] = 0.15, ["handheld"] = 0.2 }),
                    TestQuiz.Option("japanese", new() { ["spicy"] = 0.2, ["handheld"] = 0.4 }),
                    TestQuiz.Option("mediterranean", new() { ["spicy"] = 0.1 }),
                    TestQuiz.Option("french", new() { ["spicy"] = 0.05, ["handheld"] = 0.1 }),
                ],
            },
            DinnerQuestion("main", 1, "beans", "tofu", "chickpeas", "lentils", "mushrooms"),
        ],
        TraitQuestions =
        [
            new TraitQuestion { Id = "warm", Text = "Warm?", Trait = "warm" },
            new TraitQuestion { Id = "spicy", Text = "Spicy?", Trait = "spicy" },
            new TraitQuestion { Id = "handheld", Text = "Handheld?", Trait = "handheld" },
        ],
    };

    private static Question GroupedDimension(string id, int position, params (string Id, AnswerOption[] Options)[] groups) => new()
    {
        Id = id,
        QueryPosition = position,
        DropOrder = position,
        Groups = [.. groups.Select(g => new OptionGroup { Id = g.Id, Label = g.Id, Options = g.Options })],
        Options = [.. groups.SelectMany(g => g.Options)],
    };

    private static QuestionCatalog PairingCatalog() => new()
    {
        Questions =
        [
            GroupedDimension("format", 3, ("dishes",
            [
                TestQuiz.Option("gnocchi") with { GoesWith = ["europe"] },
                TestQuiz.Option("salad"),
                TestQuiz.Option("pie") with { GoesWith = ["atlantis"] },
            ])),
            GroupedDimension("cuisine", 2,
                ("europe", [TestQuiz.Option("italian"), TestQuiz.Option("french")]),
                ("asia", [TestQuiz.Option("thai"), TestQuiz.Option("japanese")])),
            GroupedDimension("main", 1, ("legumes", [TestQuiz.Option("tofu")])),
        ],
    };

    private static List<string> PlanEveryPairing()
    {
        var catalog = PairingCatalog();
        var options = new QuizOptions { ShortlistSize = 10, MaxShortlistSize = 10, QueriesPerBatch = 100 };
        var plan = CreatePlanner(options, catalog).Plan(Uniform(catalog), new Evidence(), [], 1, 0);

        return [.. plan.Queries.Select(q => q.Text)];
    }

    private static string[] PairedWithEveryCuisine(string format) =>
        [.. new[] { "italian", "french", "thai", "japanese" }.Select(cuisine => $"tofu {cuisine} {format} recipe")];

    private static List<BatchPlan> PlanForEverySeed(params QuizAnswer[] answers) =>
        PlanForEverySeed(DinnerCatalog(), new Evidence { Answers = answers });

    private static List<BatchPlan> PlanForEverySeed(QuestionCatalog catalog, Evidence evidence)
    {
        var options = new QuizOptions();
        var belief = new TasteCalculator(catalog, options).Calculate(evidence);
        var planner = CreatePlanner(options, catalog);

        return [.. Enumerable.Range(0, Seeds).Select(seed => planner.Plan(belief, evidence, [], seed, 0))];
    }

    private static QuizAnswer[] Yes(params string[] questionIds) =>
        [.. questionIds.Select(id => new QuizAnswer(id, AnswerValues.Yes))];

    private static List<string?> Named(BatchPlan plan, string dimension) =>
        [.. plan.Queries.Select(q => q.Selections.TryGetValue(dimension, out var option) ? option.Id : null)];

    public static TheoryData<string[]> LikedSets => new()
    {
        Array.Empty<string>(),
        new[] { "main:chickpeas" },
        new[] { "format:soup", "cuisine:mexican", "main:chickpeas" },
        new[] { "format:soup", "format:sandwich", "cuisine:mexican", "main:beans" },
        new[] { "main:beans", "main:tofu", "main:chickpeas", "main:lentils" },
        new[] { "format:soup", "format:stew", "format:pasta", "format:bake", "format:salad", "format:burger", "main:tofu" },
    };

    [Fact]
    public void Plan_YesToSoupWrapMexicanAndBeans_AlwaysPlansBothDishes()
    {
        // Arrange
        var answers = Yes("format:soup", "format:sandwich", "cuisine:mexican", "main:beans");

        // Act
        var plans = PlanForEverySeed(answers);

        // Assert
        Assert.All(plans, plan =>
        {
            var texts = plan.Queries.Select(q => q.Text).ToList();
            Assert.Contains("beans mexican soup recipe", texts);
            Assert.Contains("beans mexican sandwich recipe", texts);
        });
    }

    [Fact]
    public void Plan_TraitAnswersAgainstALikedFormat_StillPlansBothDishes()
    {
        // Arrange
        var evidence = new Evidence
        {
            Answers =
            [
                .. Yes("format:soup", "format:sandwich", "cuisine:mexican", "main:beans"),
                new QuizAnswer("handheld", AnswerValues.No),
                new QuizAnswer("spicy", AnswerValues.No),
                new QuizAnswer("warm", AnswerValues.No),
            ],
        };

        // Act
        var plans = PlanForEverySeed(TraitDinnerCatalog(), evidence);

        // Assert
        Assert.All(plans, plan =>
        {
            var texts = plan.Queries.Select(q => q.Text).ToList();
            Assert.Contains("beans mexican soup recipe", texts);
            Assert.Contains("beans mexican sandwich recipe", texts);
        });
    }

    [Fact]
    public void Plan_LikedOptionRuledOutByTypedIngredient_IsNotSearched()
    {
        // Arrange
        var evidence = new Evidence
        {
            Answers = Yes("main:beans", "main:tofu"),
            NegativeIngredients = ["beans"],
        };

        // Act
        var plans = PlanForEverySeed(DinnerCatalog(), evidence);

        // Assert
        Assert.All(plans, plan =>
        {
            Assert.DoesNotContain("beans", Named(plan, "main"));
            Assert.Contains("tofu", Named(plan, "main"));
        });
    }

    [Fact]
    public void Plan_OnlyLikedIngredientRuledOut_StillPlansBothLikedDishes()
    {
        // Arrange
        var evidence = new Evidence
        {
            Answers = Yes("format:soup", "format:sandwich", "cuisine:mexican", "main:beans"),
            NegativeIngredients = ["beans"],
        };

        // Act
        var plans = PlanForEverySeed(DinnerCatalog(), evidence);

        // Assert
        Assert.All(plans, plan =>
        {
            Assert.DoesNotContain("beans", Named(plan, "main"));
            var dishes = plan.Queries
                .Where(q => q.Selections.TryGetValue("cuisine", out var cuisine) && cuisine.Id == "mexican")
                .Select(q => q.Selections.GetValueOrDefault("format")?.Id)
                .ToList();
            Assert.Contains("soup", dishes);
            Assert.Contains("sandwich", dishes);
        });
    }

    [Theory]
    [MemberData(nameof(LikedSets))]
    public void Plan_LikedOptions_NamesNoOptionInMoreThanThreeQueries(string[] liked)
    {
        // Arrange
        var answers = Yes(liked);

        // Act
        var plans = PlanForEverySeed(answers);

        // Assert
        Assert.All(plans, plan =>
        {
            Assert.Equal(6, plan.Queries.Count);
            foreach (var dimension in new[] { "format", "cuisine", "main" })
            {
                Assert.All(Named(plan, dimension).GroupBy(id => id), g => Assert.InRange(g.Count(), 1, g.Key is null ? 2 : 3));
            }
        });
    }

    [Theory]
    [MemberData(nameof(LikedSets))]
    public void Plan_LikedOptions_NamesAtLeastTwoOfEachDimension(string[] liked)
    {
        // Arrange
        var answers = Yes(liked);

        // Act
        var plans = PlanForEverySeed(answers);

        // Assert
        Assert.All(plans, plan =>
        {
            foreach (var dimension in new[] { "format", "cuisine", "main" })
            {
                Assert.True(Named(plan, dimension).OfType<string>().Distinct().Count() >= 2);
            }
        });
    }

    [Fact]
    public void Plan_FourLikedIngredients_SearchesAllOfThem()
    {
        // Arrange
        var answers = Yes("main:beans", "main:tofu", "main:chickpeas", "main:lentils");

        // Act
        var plans = PlanForEverySeed(answers);

        // Assert
        Assert.All(plans, plan => Assert.Superset(
            new HashSet<string?> { "beans", "tofu", "chickpeas", "lentils" },
            Named(plan, "main").ToHashSet()));
    }

    [Fact]
    public void Plan_OneLikedIngredient_NamesItInExactlyThreeQueries()
    {
        // Arrange
        var answers = Yes("main:chickpeas");

        // Act
        var plans = PlanForEverySeed(answers);

        // Assert
        Assert.All(plans, plan => Assert.Equal(3, Named(plan, "main").Count(id => id == "chickpeas")));
    }

    [Fact]
    public void Plan_AllButOneOfEachRuledOut_StillPlansSearches()
    {
        // Arrange
        string[] kept = ["format:soup", "cuisine:mexican", "main:chickpeas"];
        var answers = DinnerCatalog().GetOptionQuestions()
            .Where(q => !kept.Contains(q.Id))
            .Select(q => new QuizAnswer(q.Id, AnswerValues.No))
            .ToArray();

        // Act
        var plans = PlanForEverySeed(answers);

        // Assert
        Assert.All(plans, plan =>
        {
            Assert.Equal(
                ["chickpeas mexican recipe", "chickpeas mexican soup recipe", "chickpeas soup recipe", "mexican soup recipe"],
                plan.Queries.Select(q => q.Text).Order());
        });
    }

    [Fact]
    public void Plan_SameSeedAndRoundWithLikedOptions_ReturnsSameQueries()
    {
        // Arrange
        var answers = Yes("format:soup", "format:sandwich", "cuisine:mexican", "main:beans");

        // Act
        var first = PlanForEverySeed(answers);
        var second = PlanForEverySeed(answers);

        // Assert
        Assert.Equal(
            first.Select(p => string.Join('|', p.Queries.Select(q => q.Text))),
            second.Select(p => string.Join('|', p.Queries.Select(q => q.Text))));
    }

    [Fact]
    public void Plan_MoreYesesThanMaxShortlistSize_ShortlistsAtMostThatMany()
    {
        // Arrange
        var catalog = DinnerCatalog();
        var options = new QuizOptions { QueriesPerBatch = 1000, MaxShortlistSize = 4 };
        var evidence = new Evidence
        {
            Answers = Yes("main:beans", "main:tofu", "main:chickpeas", "main:lentils", "main:mushrooms"),
        };
        var belief = new TasteCalculator(catalog, options).Calculate(evidence);

        // Act
        var plan = CreatePlanner(options, catalog).Plan(belief, evidence, [], 1, 0);

        // Assert
        Assert.Equal(4, Named(plan, "main").Distinct().Count());
    }

    private static Dictionary<string, double[]> Peaked(params string[] ids) =>
        ids.ToDictionary(id => id, _ => new double[] { 10, 9, 8, 1, 1, 1 });

    [Fact]
    public void Plan_OptionWithGoesWith_IsOnlyPairedWithTheNamedGroups()
    {
        // Arrange
        string[] expected = ["tofu french gnocchi recipe", "tofu italian gnocchi recipe"];

        // Act
        var texts = PlanEveryPairing();

        // Assert
        Assert.Equal(expected, texts.Where(text => text.Contains("gnocchi")).Order());
    }

    [Theory]
    [InlineData("salad")]
    [InlineData("pie")]
    public void Plan_NoGoesWithOrOnlyUnknownNames_PairsWithEveryOption(string format)
    {
        // Arrange
        var expected = PairedWithEveryCuisine(format);

        // Act
        var texts = PlanEveryPairing();

        // Assert
        Assert.Equal(expected.Order(), texts.Where(text => text.Contains(format)).Order());
    }

    [Fact]
    public void Plan_NothingGoesTogether_StillSearchesThemTogether()
    {
        // Arrange
        var catalog = PairingCatalog();
        var belief = TestBeliefs.Create(catalog, new()
        {
            ["format"] = [1, 0, 0],
            ["cuisine"] = [0, 0, 1, 0],
        });

        // Act
        var plan = CreatePlanner(catalog: catalog).Plan(belief, new Evidence(), [], 1, 0);

        // Assert
        Assert.Equal("tofu thai gnocchi recipe", Assert.Single(plan.Queries).Text);
    }

    [Theory]
    [InlineData("format:salad", "cuisine:italian", "tofu thai recipe")]
    [InlineData("cuisine:italian", "format:salad", "tofu gnocchi recipe")]
    public void Plan_LikedOptionFittingNoOtherLike_IsSearchedWithoutTheOneItClashesWith(
        string ruledOut, string alsoLiked, string expected)
    {
        // Arrange
        var catalog = new QuestionCatalog
        {
            Questions =
            [
                GroupedDimension("format", 3, ("dishes",
                [
                    TestQuiz.Option("gnocchi") with { GoesWith = ["europe"] },
                    TestQuiz.Option("salad"),
                ])),
                GroupedDimension("cuisine", 2,
                    ("europe", [TestQuiz.Option("italian")]),
                    ("asia", [TestQuiz.Option("thai")])),
                GroupedDimension("main", 1, ("legumes", [TestQuiz.Option("tofu")])),
            ],
        };
        var evidence = new Evidence
        {
            Answers =
            [
                .. Yes("format:gnocchi", "cuisine:thai", "main:tofu", alsoLiked),
                new QuizAnswer(ruledOut, AnswerValues.No),
            ],
        };

        // Act
        var plans = PlanForEverySeed(catalog, evidence);

        // Assert
        Assert.All(plans, plan =>
        {
            var texts = plan.Queries.Select(q => q.Text).ToList();
            Assert.Contains(expected, texts);
            Assert.DoesNotContain("tofu thai gnocchi recipe", texts);
        });
    }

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
    public void Plan_Vegan_NeverSearchesAnOptionNotForVegans()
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
                    Options = [TestQuiz.Option("chicken") with { NotFor = ["vegan"] }, TestQuiz.Option("tofu")],
                },
            ],
        };
        var evidence = new Evidence { Diet = "vegan" };
        var belief = new TasteCalculator(catalog, Options).Calculate(evidence);

        // Act
        var plan = CreatePlanner(catalog: catalog).Plan(belief, evidence, [], 1, 0);

        // Assert
        Assert.Equal("vegan tofu recipe", Assert.Single(plan.Queries).Text);
    }

    [Theory]
    [InlineData("dinner", "vegan dinner")]
    [InlineData("Vegan", "vegan")]
    public void Plan_DietSet_LeadsEverySearchAndFallbackOnce(string baseTerm, string expectedStart)
    {
        // Arrange
        var evidence = new Evidence { Diet = "vegan" };

        // Act
        var plan = CreatePlanner().Plan(Uniform(), evidence, [baseTerm], 1, 0);

        // Assert
        Assert.NotEmpty(plan.Fallbacks);
        Assert.All(plan.Queries.Concat(plan.Fallbacks), q =>
        {
            Assert.StartsWith($"{expectedStart} ", q.Text);
            Assert.Single(q.Text.Split(' '), word => string.Equals(word, "vegan", StringComparison.OrdinalIgnoreCase));
        });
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

    [Fact]
    public void Plan_NoToGroup_SearchesNoneOfItsOptions()
    {
        // Arrange
        var evidence = GroupedQuiz.Answered(GroupedQuiz.No("main/legumes"));

        // Act
        var searched = SearchedMains(evidence);

        // Assert
        Assert.NotEmpty(searched);
        Assert.DoesNotContain(searched, id => id is "chickpeas" or "lentils" or "beans");
    }

    [Fact]
    public void Plan_PicksOnTiles_SearchesEveryPickedOptionInOnePlanAndNotTheRest()
    {
        // Arrange
        var options = new QuizOptions { ShortlistSize = 1 };
        var evidence = GroupedQuiz.Answered(
            GroupedQuiz.Yes("main/legumes"), GroupedQuiz.Yes("main/legumes/options", "lentils", "beans"));
        var belief = new TasteCalculator(GroupedQuiz.Catalog, options).Calculate(evidence);
        var planner = CreatePlanner(options, GroupedQuiz.Catalog);

        // Act
        var plan = planner.Plan(belief, evidence, [], 1, 0);
        var searched = plan.Queries
            .Where(q => q.Selections.ContainsKey("main"))
            .Select(q => q.Selections["main"].Id)
            .ToList();

        // Assert
        Assert.Contains("lentils", searched);
        Assert.Contains("beans", searched);
        Assert.DoesNotContain("chickpeas", searched);
    }

    private static List<string> SearchedMains(Evidence evidence)
    {
        var options = new QuizOptions();
        var belief = new TasteCalculator(GroupedQuiz.Catalog, options).Calculate(evidence);
        var planner = CreatePlanner(options, GroupedQuiz.Catalog);

        return [.. Enumerable.Range(0, 20)
            .SelectMany(seed => planner.Plan(belief, evidence, [], seed, 0).Queries)
            .Where(q => q.Selections.ContainsKey("main"))
            .Select(q => q.Selections["main"].Id)
            .Distinct()];
    }
}

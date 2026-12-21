using Forkcast.Domain.Queries;
using Forkcast.Domain.Questions;
using Forkcast.Domain.Quiz;
using Forkcast.Domain.Tests.Quiz;

namespace Forkcast.Domain.Tests.Queries;

public class QueryPlannerTests
{
    private static readonly QuizOptions Options = new() { QueriesPerBatch = 3 };
    private static readonly HypothesisSpace Space = new(TestQuiz.Catalog, Options);

    private static QueryPlanner CreatePlanner(QuizOptions? options = null, QuestionCatalog? catalog = null)
    {
        catalog ??= TestQuiz.Catalog;
        return new QueryPlanner(catalog, new QueryBuilder(catalog), options ?? Options);
    }

    private static Belief Uniform(HypothesisSpace? space = null)
    {
        space ??= Space;
        return new Belief(space.Hypotheses, [.. space.Hypotheses.Select(_ => 1.0)]);
    }

    private static Belief Peaked(Func<Hypothesis, bool> top) =>
        new(Space.Hypotheses, [.. Space.Hypotheses.Select(h => top(h) ? 1000.0 : 1.0)]);

    private static bool IsSoupLentilsQuick(Hypothesis hypothesis) =>
        hypothesis.Contains("format", "soup") && hypothesis.Contains("main", "lentils") && hypothesis.Contains("time", "quick");

    [Fact]
    public void Plan_SameSeedAndRound_ReturnsSameQueries()
    {
        // Arrange
        var planner = CreatePlanner();

        // Act
        var first = planner.Plan(Uniform(), new Evidence(), 42, 3);
        var second = planner.Plan(Uniform(), new Evidence(), 42, 3);

        // Assert
        Assert.Equal(first.Queries.Select(q => q.Text), second.Queries.Select(q => q.Text));
    }

    [Fact]
    public void Plan_DifferentRounds_PicksDifferentHypotheses()
    {
        // Arrange
        var planner = CreatePlanner();

        // Act
        var plans = Enumerable.Range(0, 10).Select(round => planner.Plan(Uniform(), new Evidence(), 42, round)).ToList();

        // Assert
        Assert.True(plans.Select(p => string.Join('|', p.Queries.Select(q => q.Text))).Distinct().Count() > 1);
        Assert.All(plans, p => Assert.Equal(3, p.Queries.Count));
    }

    [Fact]
    public void Plan_PeakedBelief_AlwaysPlansTheTopHypothesis()
    {
        // Arrange
        var planner = CreatePlanner();
        var belief = Peaked(IsSoupLentilsQuick);

        // Act
        var plans = Enumerable.Range(0, 20).Select(round => planner.Plan(belief, new Evidence(), 7, round)).ToList();

        // Assert
        Assert.All(plans, p => Assert.Contains("quick lentils soup recipe", p.Queries.Select(q => q.Text)));
    }

    [Fact]
    public void Plan_LowerSharpness_PlansLessLikelyHypothesesMoreOften()
    {
        // Arrange
        var belief = new Belief(Space.Hypotheses, [.. Space.Hypotheses.Select(h =>
            IsSoupLentilsQuick(h) ? 10000.0 : h.Contains("format", "salad") ? 1.0 : 100.0)]);
        int CountSaladQueries(double sharpness) => Enumerable.Range(0, 50)
            .Select(round => CreatePlanner(Options with { PlanSharpness = sharpness }).Plan(belief, new Evidence(), 7, round))
            .Sum(p => p.Queries.Count(q => q.Selections.TryGetValue("format", out var format) && format.Id == "salad"));

        // Act
        var sharp = CountSaladQueries(1);
        var flat = CountSaladQueries(0.3);

        // Assert
        Assert.True(flat > sharp, $"flat {flat}, sharp {sharp}");
    }

    [Fact]
    public void Plan_FlatSampling_StillPlansTheMostLikelyHypothesisFirst()
    {
        // Arrange
        var belief = new Belief(Space.Hypotheses, [.. Space.Hypotheses.Select(h => IsSoupLentilsQuick(h) ? 2.0 : 1.0)]);
        var planner = CreatePlanner(Options with { PlanSharpness = 0.1 });

        // Act
        var plans = Enumerable.Range(0, 20).Select(round => planner.Plan(belief, new Evidence(), 3, round)).ToList();

        // Assert
        Assert.All(plans, p => Assert.Equal("quick lentils soup recipe", p.Queries[0].Text));
    }

    [Fact]
    public void Plan_SampledQueries_AreOrderedByWeight()
    {
        // Arrange
        var belief = new Belief(Space.Hypotheses, [.. Space.Hypotheses.Select((_, i) => i + 1.0)]);

        // Act
        var plan = CreatePlanner().Plan(belief, new Evidence(), 5, 0);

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
        var space = new HypothesisSpace(catalog, options);

        // Act
        var plan = CreatePlanner(options, catalog).Plan(Uniform(space), new Evidence(), 1, 0);

        // Assert
        Assert.Equal("beans recipe", Assert.Single(plan.Queries).Text);
    }

    [Fact]
    public void Plan_AnyDimension_IsLeftOutOfTheText()
    {
        // Arrange
        var options = Options with { MinTerms = 1 };
        var space = new HypothesisSpace(TestQuiz.Catalog, options);
        var belief = new Belief(space.Hypotheses, [.. space.Hypotheses.Select(h => h.Selections.Keys.SequenceEqual(["main"]) && h.Contains("main", "tofu") ? 1.0 : 0)]);

        // Act
        var plan = CreatePlanner(options).Plan(belief, new Evidence(), 1, 0);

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
        var plan = CreatePlanner().Plan(Uniform(), evidence, 1, 0);

        // Assert
        Assert.All(plan.Queries, q => Assert.Contains("spinach", q.Text));
        Assert.All(plan.Queries, q => Assert.Equal(["spinach"], q.Answers.PositiveIngredients));
    }

    [Fact]
    public void Plan_MostLikelyHypothesis_FallbacksFollowDropOrder()
    {
        // Arrange
        var belief = Peaked(IsSoupLentilsQuick);

        // Act
        var plan = CreatePlanner(Options with { QueriesPerBatch = 1, PlanSharpness = 1 }).Plan(belief, new Evidence(), 1, 0);

        // Assert
        Assert.Equal("quick lentils soup recipe", Assert.Single(plan.Queries).Text);
        Assert.Equal(["lentils soup recipe", "lentils recipe"], plan.Fallbacks.Select(f => f.Text));
        Assert.Equal(["format", "main"], plan.Fallbacks[0].Selections.Keys.Order());
        Assert.Equal(["main"], plan.Fallbacks[1].Selections.Keys);
    }
}

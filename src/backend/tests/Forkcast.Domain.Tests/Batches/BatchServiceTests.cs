using Forkcast.Domain.Batches;
using Forkcast.Domain.Diagnostics;
using Forkcast.Domain.Queries;
using Forkcast.Domain.Questions;
using Forkcast.Domain.Quiz;
using Forkcast.Domain.Selection;
using Forkcast.Domain.Tests.Selection;

namespace Forkcast.Domain.Tests.Batches;

public class BatchServiceTests
{
    private static readonly QuestionCatalog Catalog = new()
    {
        Questions =
        [
            CreateQuestion("format", 3, 2, "stew"),
            CreateQuestion("cuisine", 2, 1, "indian"),
            CreateQuestion("main", 1, 3, "lentils"),
        ],
    };

    private static Question CreateQuestion(string id, int queryPosition, int dropOrder, params string[] options) =>
        new()
        {
            Id = id,
            QueryPosition = queryPosition,
            DropOrder = dropOrder,
            Options = [.. options.Select(o => new AnswerOption { Id = o, Label = o, Terms = [o] })],
        };

    private static BatchService CreateService(StubRecipeSource source, QuestionCatalog? catalog = null)
    {
        catalog ??= Catalog;
        var options = new SelectionOptions { BatchSize = 10, MinResults = 2 };
        var quizOptions = new QuizOptions();
        var matcher = new RecipeMatcher();
        var scorer = new RelevanceScorer(matcher);
        var selector = new CandidateSelector(
            new CandidateValidator(catalog), new CandidateRanker(scorer), new CandidateDeduplicator(), scorer, matcher, options);

        return new BatchService(
            new TasteCalculator(catalog, quizOptions),
            new QuizStatusCalculator(catalog, quizOptions),
            new QueryPlanner(catalog, new QueryBuilder(catalog), quizOptions),
            matcher,
            scorer,
            source,
            selector,
            options);
    }

    private static Candidate Recipe(int number) =>
        Candidates.Create($"Lentil Dish {number}", $"https://example.com/{number}");

    [Fact]
    public async Task FindAsync_EnoughResultsFromPlannedQueries_DoesNotUseFallbacks()
    {
        // Arrange
        var source = new StubRecipeSource(_ => [Recipe(1), Recipe(2)]);
        var service = CreateService(source);
        var evidence = new Evidence();
        Uri[] seen = [];

        // Act
        var batch = await service.FindAsync(evidence, [], seen, 1, 0);

        // Assert
        Assert.Equal(2, batch.Cards.Count);
        Assert.Single(source.Queries);
        Assert.Equal("lentils indian stew recipe", source.Queries[0][0]);
    }

    [Fact]
    public async Task FindAsync_TooFewResults_UsesFallbacksUntilEnough()
    {
        // Arrange
        var source = new StubRecipeSource(q => q == "lentils recipe" ? [Recipe(1), Recipe(2)] : []);
        var service = CreateService(source);
        var evidence = new Evidence();
        Uri[] seen = [];

        // Act
        var batch = await service.FindAsync(evidence, [], seen, 1, 0);

        // Assert
        Assert.Equal(2, batch.Cards.Count);
        Assert.Equal(["lentils recipe"], source.Queries[^1]);
    }

    [Fact]
    public async Task FindAsync_PlannedAndFallbackResults_CombinesThem()
    {
        // Arrange
        var source = new StubRecipeSource(q => q switch
        {
            "lentils indian stew recipe" => [Recipe(1)],
            "lentils recipe" => [Recipe(2)],
            _ => [],
        });
        var service = CreateService(source);
        var evidence = new Evidence();
        Uri[] seen = [];

        // Act
        var batch = await service.FindAsync(evidence, [], seen, 1, 0);

        // Assert
        Assert.Equal(["Lentil Dish 1", "Lentil Dish 2"], batch.Cards.Select(c => c.Candidate.Title));
    }

    [Fact]
    public async Task FindAsync_FallbackSearch_ExcludesSeenAndAlreadyFoundUrls()
    {
        // Arrange
        var source = new StubRecipeSource(q => q == "lentils indian stew recipe" ? [Recipe(1)] : []);
        var service = CreateService(source);
        var evidence = new Evidence();
        Uri[] seen = [Recipe(9).Url];

        // Act
        var batch = await service.FindAsync(evidence, [], seen, 1, 0);

        // Assert
        Assert.Single(batch.Cards);
        Assert.Equal([Recipe(9).Url], source.Excluded[0]);
        Assert.Equal([Recipe(9).Url, Recipe(1).Url], source.Excluded[1]);
    }

    [Fact]
    public async Task FindAsync_SourceReturnsSeenUrl_LeavesItOut()
    {
        // Arrange
        var source = new StubRecipeSource(_ => [Recipe(1), Recipe(2), Recipe(3)]);
        var service = CreateService(source);
        var evidence = new Evidence();
        Uri[] seen = [Recipe(1).Url];

        // Act
        var batch = await service.FindAsync(evidence, [], seen, 1, 0);

        // Assert
        Assert.Equal(["Lentil Dish 2", "Lentil Dish 3"], batch.Cards.Select(c => c.Candidate.Title));
    }

    [Fact]
    public async Task FindAsync_NothingFound_ReturnsEmptyBatch()
    {
        // Arrange
        var source = new StubRecipeSource(_ => []);
        var service = CreateService(source);
        var evidence = new Evidence();
        Uri[] seen = [];

        // Act
        var batch = await service.FindAsync(evidence, [], seen, 1, 0);

        // Assert
        Assert.Empty(batch.Cards);
    }

    [Fact]
    public async Task FindAsync_SeveralPlannedQueries_SendsThemInOneCall()
    {
        // Arrange
        var catalog = Catalog with { Questions = [.. Catalog.Questions.SkipLast(1), CreateQuestion("main", 1, 3, "lentils", "beans")] };
        var source = new StubRecipeSource(_ => [Recipe(1), Recipe(2)]);
        var service = CreateService(source, catalog);

        // Act
        await service.FindAsync(new Evidence(), [], [], 1, 0);

        // Assert
        var queries = Assert.Single(source.Queries);
        Assert.Equal(["beans indian stew recipe", "lentils indian stew recipe"], queries.Order());
    }

    [Fact]
    public async Task FindAsync_CardsFromDifferentQueries_CarryTheOptionsTheirRecipesMention()
    {
        // Arrange
        var catalog = Catalog with { Questions = [.. Catalog.Questions.SkipLast(1), CreateQuestion("main", 1, 3, "lentils", "beans")] };
        var source = new StubRecipeSource(q => q.StartsWith("beans")
            ? [Candidates.Create("Bean Stew", "https://example.com/beans")]
            : [Recipe(1)]);
        var service = CreateService(source, catalog);

        // Act
        var batch = await service.FindAsync(new Evidence(), [], [], 1, 0);

        // Assert
        var beans = Assert.Single(batch.Cards, c => c.Candidate.Title == "Bean Stew");
        var lentils = Assert.Single(batch.Cards, c => c.Candidate.Title == "Lentil Dish 1");
        Assert.Equal("beans", beans.Selections["main"]);
        Assert.Equal("lentils", lentils.Selections["main"]);
        Assert.False(lentils.Selections.ContainsKey("cuisine"));
    }

    [Fact]
    public async Task FindAsync_ContradictoryEvidence_ThrowsBeforeSearching()
    {
        // Arrange
        var source = new StubRecipeSource(_ => [Recipe(1)]);
        var service = CreateService(source);
        var evidence = new Evidence { NegativeIngredients = ["lentils"] };

        // Act
        var exception = await Record.ExceptionAsync(() => service.FindAsync(evidence, [], [], 1, 0));

        // Assert
        Assert.IsType<ContradictoryAnswersException>(exception);
        Assert.Empty(source.Queries);
    }

    [Fact]
    public async Task FindAsync_MixedCandidates_TracesEachOutcome()
    {
        // Arrange
        Candidate[] found = [Recipe(1), Recipe(2), Candidates.Create("Chocolate Cake", "https://example.com/cake"), Recipe(1)];
        var source = new StubRecipeSource(_ => found);
        var service = CreateService(source);
        Uri[] seen = [];

        // Act
        var batch = await service.FindAsync(new Evidence(), [], seen, 1, 0);

        // Assert
        Assert.Equal(
            [CandidateOutcomes.Selected, CandidateOutcomes.Selected, CandidateOutcomes.Rejected, CandidateOutcomes.Dropped],
            batch.Trace!.Candidates.Select(c => c.Outcome));
        Assert.Equal("Mentions none of: stew, indian, lentils.", batch.Trace.Candidates[2].Reason);
    }

    [Fact]
    public async Task FindAsync_PlannedQuerySearched_TracesItsCounts()
    {
        // Arrange
        Candidate[] found = [Recipe(1), Recipe(2), Candidates.Create("Chocolate Cake", "https://example.com/cake")];
        var source = new StubRecipeSource(_ => found);
        var service = CreateService(source);
        Uri[] seen = [];

        // Act
        var batch = await service.FindAsync(new Evidence(), [], seen, 1, 0);

        // Assert
        var query = batch.Trace!.Queries[0];
        Assert.Equal(("lentils indian stew recipe", false, true), (query.Text, query.IsFallback, query.IsSearched));
        Assert.Equal((3, 2, 2), (query.Found, query.Valid, query.Selected));
        Assert.All(batch.Trace.Queries.Where(q => q.IsFallback), q => Assert.False(q.IsSearched));
    }

    [Fact]
    public async Task FindAsync_CardMentioningOtherOptions_CarriesTheRecipesSelections()
    {
        // Arrange
        var catalog = Catalog with { Questions = [.. Catalog.Questions.SkipLast(1), CreateQuestion("main", 1, 3, "lentils", "beans")] };
        var source = new StubRecipeSource(_ => [Candidates.Create("Indian Bean Stew", "https://example.com/beans")]);
        var service = CreateService(source, catalog);

        // Act
        var batch = await service.FindAsync(new Evidence(), [], [], 1, 0);

        // Assert
        var card = Assert.Single(batch.Cards);
        Assert.Equal("beans", card.Selections["main"]);
        Assert.Equal("indian", card.Selections["cuisine"]);
        Assert.Equal("stew", card.Selections["format"]);
    }

    [Fact]
    public async Task FindAsync_CardWhoseTitleAndTagsDisagree_CarriesTheOptionNamedInTheTitle()
    {
        // Arrange
        var catalog = Catalog with { Questions = [.. Catalog.Questions.SkipLast(1), CreateQuestion("main", 1, 3, "lentils", "beans")] };
        var source = new StubRecipeSource(_ => [Candidates.Create("Bean Stew", "https://example.com/beans") with { Keywords = ["lentils"] }]);
        var service = CreateService(source, catalog);

        // Act
        var batch = await service.FindAsync(new Evidence(), [], [], 1, 0);

        // Assert
        var card = Assert.Single(batch.Cards);
        Assert.Equal("beans", card.Selections["main"]);
    }

    [Fact]
    public async Task FindAsync_CardMentioningNoOption_FallsBackToTheQuerysSelections()
    {
        // Arrange
        var source = new StubRecipeSource(_ => [Candidates.Create("Hearty Dinner", "https://example.com/dinner")]);
        var service = CreateService(source);
        var evidence = new Evidence { PositiveIngredients = ["dinner"] };

        // Act
        var batch = await service.FindAsync(evidence, [], [], 1, 0);

        // Assert
        var card = Assert.Single(batch.Cards);
        Assert.Equal(
            new Dictionary<string, string> { ["format"] = "stew", ["cuisine"] = "indian", ["main"] = "lentils" },
            card.Selections);
    }

    [Fact]
    public async Task FindAsync_MatchedCardOfQuickQuery_KeepsTheTimeSelection()
    {
        // Arrange
        var catalog = Catalog with
        {
            Questions =
            [
                .. Catalog.Questions,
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
        var source = new StubRecipeSource(_ => [Recipe(1)]);
        var service = CreateService(source, catalog);
        var evidence = new Evidence { Answers = [new QuizAnswer("time:quick", AnswerValues.Yes)] };

        // Act
        var batch = await service.FindAsync(evidence, [], [], 1, 0);

        // Assert
        var card = Assert.Single(batch.Cards);
        Assert.Equal("lentils", card.Selections["main"]);
        Assert.Equal("quick", card.Selections["time"]);
    }

    [Fact]
    public async Task FindAsync_MixedCandidates_TracesScoreAndMatchedOptions()
    {
        // Arrange
        var source = new StubRecipeSource(_ => [Recipe(1), Candidates.Create("Chocolate Cake", "https://example.com/cake")]);
        var service = CreateService(source);

        // Act
        var batch = await service.FindAsync(new Evidence(), [], [], 1, 0);

        // Assert
        var lentils = batch.Trace!.Candidates[0];
        Assert.Equal("lentils", lentils.Matched["main"]);
        Assert.Equal(1.0 / 3, lentils.Score, 9);
        Assert.Empty(batch.Trace.Candidates[1].Matched);
        Assert.Equal(0, batch.Trace.Candidates[1].Score);
    }

    [Fact]
    public async Task FindAsync_BaseTermsNotInRecipe_SearchesWithThemAndKeepsTheRecipe()
    {
        // Arrange
        var source = new StubRecipeSource(_ => [Recipe(1), Recipe(2)]);
        var service = CreateService(source);
        string[] baseTerms = ["vegan"];

        // Act
        var batch = await service.FindAsync(new Evidence(), baseTerms, [], 1, 0);

        // Assert
        Assert.All(source.Queries.SelectMany(q => q), query => Assert.StartsWith("vegan ", query));
        Assert.Equal(2, batch.Cards.Count);
    }
}

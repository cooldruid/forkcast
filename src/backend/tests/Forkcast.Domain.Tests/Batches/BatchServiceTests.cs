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
        var selector = new CandidateSelector(
            new CandidateValidator(catalog), new CandidateRanker(), new CandidateDeduplicator(), options);

        return new BatchService(
            new BeliefCalculator(catalog, new HypothesisSpace(catalog, quizOptions), quizOptions),
            new TasteCalculator(catalog, quizOptions),
            new QuizStatusCalculator(catalog, quizOptions),
            new QueryPlanner(catalog, new QueryBuilder(catalog), quizOptions),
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
        var batch = await service.FindAsync(evidence, seen, 1, 0);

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
        var batch = await service.FindAsync(evidence, seen, 1, 0);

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
        var batch = await service.FindAsync(evidence, seen, 1, 0);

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
        var batch = await service.FindAsync(evidence, seen, 1, 0);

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
        var batch = await service.FindAsync(evidence, seen, 1, 0);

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
        var batch = await service.FindAsync(evidence, seen, 1, 0);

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
        await service.FindAsync(new Evidence(), [], 1, 0);

        // Assert
        var queries = Assert.Single(source.Queries);
        Assert.Equal(["beans indian stew recipe", "lentils indian stew recipe"], queries.Order());
    }

    [Fact]
    public async Task FindAsync_CardsFromDifferentQueries_CarryTheirQuerysSelections()
    {
        // Arrange
        var catalog = Catalog with { Questions = [.. Catalog.Questions.SkipLast(1), CreateQuestion("main", 1, 3, "lentils", "beans")] };
        var source = new StubRecipeSource(q => q.StartsWith("beans")
            ? [Candidates.Create("Bean Stew", "https://example.com/beans")]
            : [Recipe(1)]);
        var service = CreateService(source, catalog);

        // Act
        var batch = await service.FindAsync(new Evidence(), [], 1, 0);

        // Assert
        var beans = Assert.Single(batch.Cards, c => c.Candidate.Title == "Bean Stew");
        var lentils = Assert.Single(batch.Cards, c => c.Candidate.Title == "Lentil Dish 1");
        Assert.Equal("beans", beans.Selections["main"]);
        Assert.Equal("lentils", lentils.Selections["main"]);
        Assert.Equal("indian", lentils.Selections["cuisine"]);
    }

    [Fact]
    public async Task FindAsync_ContradictoryEvidence_ThrowsBeforeSearching()
    {
        // Arrange
        var source = new StubRecipeSource(_ => [Recipe(1)]);
        var service = CreateService(source);
        var evidence = new Evidence { NegativeIngredients = ["lentils"] };

        // Act
        var exception = await Record.ExceptionAsync(() => service.FindAsync(evidence, [], 1, 0));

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
        var batch = await service.FindAsync(new Evidence(), seen, 1, 0);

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
        var batch = await service.FindAsync(new Evidence(), seen, 1, 0);

        // Assert
        var query = batch.Trace!.Queries[0];
        Assert.Equal(("lentils indian stew recipe", false, true), (query.Text, query.IsFallback, query.IsSearched));
        Assert.Equal((3, 2, 2), (query.Found, query.Valid, query.Selected));
        Assert.All(batch.Trace.Queries.Where(q => q.IsFallback), q => Assert.False(q.IsSearched));
    }
}

using Forkcast.Domain.Batches;
using Forkcast.Domain.Queries;
using Forkcast.Domain.Questions;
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

    private static Question CreateQuestion(string id, int queryPosition, int dropOrder, string option) =>
        new()
        {
            Id = id,
            Text = id,
            QueryPosition = queryPosition,
            DropOrder = dropOrder,
            Options = [new AnswerOption { Id = option, Label = option, Terms = [option] }],
        };

    private static BatchService CreateService(StubRecipeSource source)
    {
        var options = new SelectionOptions { BatchSize = 10, MinResults = 2 };
        var selector = new CandidateSelector(
            new CandidateValidator(Catalog), new CandidateRanker(), new CandidateDeduplicator(), options);

        return new BatchService(
            new AnswerResolver(Catalog, new Random(42)), new QueryBuilder(Catalog), source, selector, options);
    }

    private static Candidate Recipe(int number) =>
        Candidates.Create($"Lentil Dish {number}", $"https://example.com/{number}");

    [Fact]
    public async Task FindAsync_EnoughResultsFromVariants_DoesNotUseFallbacks()
    {
        // Arrange
        var source = new StubRecipeSource(_ => [Recipe(1), Recipe(2)]);
        var service = CreateService(source);
        var answers = new Answers
        {
            Selections = new Dictionary<string, string?> { ["main"] = "lentils", ["cuisine"] = "indian", ["format"] = "stew" },
        };
        Uri[] seen = [];

        // Act
        var batch = await service.FindAsync(answers, seen);

        // Assert
        Assert.Equal(2, batch.Candidates.Count);
        Assert.Single(source.Queries);
        Assert.Equal("lentils indian stew recipe", source.Queries[0][0]);
    }

    [Fact]
    public async Task FindAsync_TooFewResults_UsesFallbacksUntilEnough()
    {
        // Arrange
        var source = new StubRecipeSource(q => q == "lentils recipe" ? [Recipe(1), Recipe(2)] : []);
        var service = CreateService(source);
        var answers = new Answers
        {
            Selections = new Dictionary<string, string?> { ["main"] = "lentils", ["cuisine"] = "indian", ["format"] = "stew" },
        };
        Uri[] seen = [];

        // Act
        var batch = await service.FindAsync(answers, seen);

        // Assert
        Assert.Equal(2, batch.Candidates.Count);
        Assert.Equal(["lentils recipe"], source.Queries[^1]);
    }

    [Fact]
    public async Task FindAsync_VariantAndFallbackResults_CombinesThem()
    {
        // Arrange
        var source = new StubRecipeSource(q => q switch
        {
            "lentils indian stew recipe" => [Recipe(1)],
            "lentils recipe" => [Recipe(2)],
            _ => [],
        });
        var service = CreateService(source);
        var answers = new Answers
        {
            Selections = new Dictionary<string, string?> { ["main"] = "lentils", ["cuisine"] = "indian", ["format"] = "stew" },
        };
        Uri[] seen = [];

        // Act
        var batch = await service.FindAsync(answers, seen);

        // Assert
        Assert.Equal(["Lentil Dish 1", "Lentil Dish 2"], batch.Candidates.Select(c => c.Title));
    }

    [Fact]
    public async Task FindAsync_FallbackSearch_ExcludesSeenAndAlreadyFoundUrls()
    {
        // Arrange
        var source = new StubRecipeSource(q => q == "lentils indian stew recipe" ? [Recipe(1)] : []);
        var service = CreateService(source);
        var answers = new Answers
        {
            Selections = new Dictionary<string, string?> { ["main"] = "lentils", ["cuisine"] = "indian", ["format"] = "stew" },
        };
        Uri[] seen = [Recipe(9).Url];

        // Act
        var batch = await service.FindAsync(answers, seen);

        // Assert
        Assert.Single(batch.Candidates);
        Assert.Equal([Recipe(9).Url], source.Excluded[0]);
        Assert.Equal([Recipe(9).Url, Recipe(1).Url], source.Excluded[1]);
    }

    [Fact]
    public async Task FindAsync_SourceReturnsSeenUrl_LeavesItOut()
    {
        // Arrange
        var source = new StubRecipeSource(_ => [Recipe(1), Recipe(2), Recipe(3)]);
        var service = CreateService(source);
        var answers = new Answers
        {
            Selections = new Dictionary<string, string?> { ["main"] = "lentils", ["cuisine"] = "indian", ["format"] = "stew" },
        };
        Uri[] seen = [Recipe(1).Url];

        // Act
        var batch = await service.FindAsync(answers, seen);

        // Assert
        Assert.Equal(["Lentil Dish 2", "Lentil Dish 3"], batch.Candidates.Select(c => c.Title));
    }

    [Fact]
    public async Task FindAsync_NothingFound_ReturnsEmptyBatch()
    {
        // Arrange
        var source = new StubRecipeSource(_ => []);
        var service = CreateService(source);
        var answers = new Answers
        {
            Selections = new Dictionary<string, string?> { ["main"] = "lentils", ["cuisine"] = "indian", ["format"] = "stew" },
        };
        Uri[] seen = [];

        // Act
        var batch = await service.FindAsync(answers, seen);

        // Assert
        Assert.Empty(batch.Candidates);
        Assert.Empty(batch.RandomPicks);
    }

    [Fact]
    public async Task FindAsync_NothingAnswered_SearchesAndReportsRandomPicks()
    {
        // Arrange
        var source = new StubRecipeSource(_ => [Recipe(1), Recipe(2)]);
        var service = CreateService(source);
        var answers = new Answers();
        Uri[] seen = [];

        // Act
        var batch = await service.FindAsync(answers, seen);

        // Assert
        Assert.Equal(["main", "format"], batch.RandomPicks.Select(p => p.QuestionId));
        Assert.Equal("lentils stew recipe", source.Queries[0][0]);
    }
}

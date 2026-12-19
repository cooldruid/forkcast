using Forkcast.Domain.Questions;
using Forkcast.Domain.Selection;

namespace Forkcast.Domain.Tests.Selection;

public class CandidateSelectorTests
{
    private readonly CandidateSelector _selector = new(
        new CandidateValidator(new QuestionCatalog { Questions = [] }),
        new CandidateRanker(),
        new CandidateDeduplicator(),
        new SelectionOptions { BatchSize = 2 });

    private static readonly Dictionary<string, Answers> NoQueries = [];

    private static readonly QuestionCatalog Catalog = new()
    {
        Questions =
        [
            new Question
            {
                Id = "main",
                QueryPosition = 1,
                DropOrder = 1,
                Options =
                [
                    new AnswerOption { Id = "lentils", Label = "Lentils", Terms = ["lentils"] },
                    new AnswerOption { Id = "tofu", Label = "Tofu", Terms = ["tofu"] },
                ],
            },
        ],
    };

    private readonly CandidateSelector _relevanceSelector = new(
        new CandidateValidator(Catalog),
        new CandidateRanker(),
        new CandidateDeduplicator(),
        new SelectionOptions { BatchSize = 10 });

    private static Answers Main(string option) =>
        new() { Selections = new Dictionary<string, string?> { ["main"] = option } };

    [Fact]
    public void Select_MoreCandidatesThanBatchSize_ReturnsBatchSize()
    {
        // Arrange
        var candidates = Enumerable.Range(1, 5).Select(i => Candidates.Create($"Dish {i}", $"https://a.com/{i}"));
        var answers = new Answers();
        Uri[] seen = [];

        // Act
        var selected = _selector.Select(candidates, NoQueries, answers, seen);

        // Assert
        Assert.Equal(["Dish 1", "Dish 2"], selected.Select(c => c.Title));
    }

    [Fact]
    public void Select_DuplicateTitles_KeepsBestRanked()
    {
        // Arrange
        Candidate[] candidates =
        [
            Candidates.Create("Stew", "https://a.com/1"),
            Candidates.Create("Stew", "https://b.com/1") with { Ingredients = ["spinach"] },
        ];
        var answers = new Answers { PositiveIngredients = ["spinach"] };
        Uri[] seen = [];

        // Act
        var selected = _selector.Select(candidates, NoQueries, answers, seen);

        // Assert
        Assert.Equal("https://b.com/1", Assert.Single(selected).Url.AbsoluteUri);
    }

    [Fact]
    public void Select_InvalidAndSeenCandidates_DoNotUseUpTheBatch()
    {
        // Arrange
        Candidate[] candidates =
        [
            Candidates.Create("Onion Stew", "https://a.com/1") with { Ingredients = ["onion"] },
            Candidates.Create("Seen Stew", "https://a.com/2"),
            Candidates.Create("Bean Stew", "https://a.com/3"),
            Candidates.Create("Pea Stew", "https://a.com/4"),
        ];
        var answers = new Answers { NegativeIngredients = ["onion"] };
        Uri[] seen = [new("https://a.com/2")];

        // Act
        var selected = _selector.Select(candidates, NoQueries, answers, seen);

        // Assert
        Assert.Equal(["Bean Stew", "Pea Stew"], selected.Select(c => c.Title));
    }

    [Fact]
    public void Select_NoCandidates_ReturnsEmpty()
    {
        // Arrange
        Candidate[] candidates = [];
        var answers = new Answers();
        Uri[] seen = [];

        // Act
        var selected = _selector.Select(candidates, NoQueries, answers, seen);

        // Assert
        Assert.Empty(selected);
    }

    [Theory]
    [InlineData("lentil query", true)]
    [InlineData("tofu query", false)]
    public void Select_CandidateFoundByQuery_IsValidatedAgainstThatQuery(string query, bool expectedKept)
    {
        // Arrange
        Candidate[] candidates = [Candidates.Create("Lentil Soup") with { Query = query }];
        var answersByQuery = new Dictionary<string, Answers> { ["lentil query"] = Main("lentils"), ["tofu query"] = Main("tofu") };
        Uri[] seen = [];

        // Act
        var selected = _relevanceSelector.Select(candidates, answersByQuery, Main("tofu"), seen);

        // Assert
        Assert.Equal(expectedKept, selected.Count == 1);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("unknown query")]
    public void Select_CandidateWithoutKnownQuery_IsValidatedAgainstDefaultAnswers(string? query)
    {
        // Arrange
        Candidate[] candidates =
        [
            Candidates.Create("Lentil Soup", "https://a.com/1") with { Query = query },
            Candidates.Create("Tofu Scramble", "https://a.com/2") with { Query = query },
        ];
        var answersByQuery = new Dictionary<string, Answers> { ["tofu query"] = Main("tofu") };
        Uri[] seen = [];

        // Act
        var selected = _relevanceSelector.Select(candidates, answersByQuery, Main("lentils"), seen);

        // Assert
        Assert.Equal("Lentil Soup", Assert.Single(selected).Title);
    }
}

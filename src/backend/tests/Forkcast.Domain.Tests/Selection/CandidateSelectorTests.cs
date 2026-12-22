using Forkcast.Domain.Questions;
using Forkcast.Domain.Quiz;
using Forkcast.Domain.Selection;
using Forkcast.Domain.Tests.Quiz;

namespace Forkcast.Domain.Tests.Selection;

public class CandidateSelectorTests
{
    private static readonly RelevanceScorer Scorer = new(new RecipeMatcher());

    private readonly CandidateSelector _selector = new(
        new CandidateValidator(new QuestionCatalog { Questions = [] }),
        new CandidateRanker(Scorer),
        new CandidateDeduplicator(),
        Scorer,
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
        new CandidateRanker(Scorer),
        new CandidateDeduplicator(),
        Scorer,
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
        var selected = _selector.Select(candidates, NoQueries, answers, TestBeliefs.Empty, seen);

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
        var selected = _selector.Select(candidates, NoQueries, answers, TestBeliefs.Empty, seen);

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
        var selected = _selector.Select(candidates, NoQueries, answers, TestBeliefs.Empty, seen);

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
        var selected = _selector.Select(candidates, NoQueries, answers, TestBeliefs.Empty, seen);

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
        var selected = _relevanceSelector.Select(candidates, answersByQuery, Main("tofu"), TestBeliefs.Empty, seen);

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
        var selected = _relevanceSelector.Select(candidates, answersByQuery, Main("lentils"), TestBeliefs.Empty, seen);

        // Assert
        Assert.Equal("Lentil Soup", Assert.Single(selected).Title);
    }

    private readonly CandidateSelector _cappedSelector = new(
        new CandidateValidator(new QuestionCatalog { Questions = [] }),
        new CandidateRanker(Scorer),
        new CandidateDeduplicator(),
        Scorer,
        new SelectionOptions { BatchSize = 4, MaxCardsPerQuery = 2 });

    private static IEnumerable<Candidate> FromQuery(string query, int count) =>
        Enumerable.Range(1, count).Select(i => Candidates.Create($"{query} {i}", $"https://{query}.com/{i}") with { Query = query });

    private static readonly TasteBelief SoupAndLentilsBelief =
        TestBeliefs.Create(ScoringCatalog.Create(), new() { ["format"] = [8, 1, 1], ["main"] = [8, 6, 1] });

    private static IEnumerable<Candidate> Titled(string query, string title, int count) =>
        Enumerable.Range(1, count).Select(i => Candidates.Create($"{title} {i}", $"https://{query}.com/{i}") with { Query = query });

    [Fact]
    public void Select_OneQueryScoresSlightlyHigher_CapsItsCardsForVariety()
    {
        // Arrange
        Candidate[] candidates = [.. Titled("a", "Lentil Soup", 5), .. Titled("b", "Tofu Soup", 3)];
        var order = new[] { "a", "b" };

        // Act
        var selected = _cappedSelector.Select(candidates, NoQueries, new Answers(), SoupAndLentilsBelief, [], order);

        // Assert
        Assert.Equal(["Lentil Soup 1", "Lentil Soup 2", "Tofu Soup 1", "Tofu Soup 2"], selected.Select(c => c.Title));
    }

    [Fact]
    public void Select_OtherQueryScoresMuchLower_IsNotPulledAheadOfTheCappedQuery()
    {
        // Arrange
        Candidate[] candidates = [.. Titled("a", "Lentil Soup", 8), .. Titled("b", "Chocolate Cake", 3)];
        var selector = new CandidateSelector(
            new CandidateValidator(new QuestionCatalog { Questions = [] }),
            new CandidateRanker(Scorer),
            new CandidateDeduplicator(),
            Scorer,
            new SelectionOptions { BatchSize = 11, MaxCardsPerQuery = 4 });

        // Act
        var selected = selector.Select(candidates, NoQueries, new Answers(), SoupAndLentilsBelief, [], ["a", "b"]);

        // Assert
        Assert.Equal(
            [.. Enumerable.Range(1, 8).Select(i => $"Lentil Soup {i}"), .. Enumerable.Range(1, 3).Select(i => $"Chocolate Cake {i}")],
            selected.Select(c => c.Title));
    }

    [Fact]
    public void Select_OtherQueryMentionsFewerWantedIngredients_IsNotPulledAheadOfTheCappedQuery()
    {
        // Arrange
        Candidate[] candidates =
        [
            .. Titled("a", "Spinach Lentil Soup", 3),
            .. Titled("b", "Lentil Soup", 2),
        ];
        var answers = new Answers { PositiveIngredients = ["spinach", "lentil"] };
        var selector = new CandidateSelector(
            new CandidateValidator(new QuestionCatalog { Questions = [] }),
            new CandidateRanker(Scorer),
            new CandidateDeduplicator(),
            Scorer,
            new SelectionOptions { BatchSize = 5, MaxCardsPerQuery = 1 });

        // Act
        var selected = selector.Select(candidates, NoQueries, answers, SoupAndLentilsBelief, [], ["a", "b"]);

        // Assert
        Assert.Equal(["Spinach Lentil Soup 1", "Spinach Lentil Soup 2", "Spinach Lentil Soup 3", "Lentil Soup 1", "Lentil Soup 2"], selected.Select(c => c.Title));
    }

    [Fact]
    public void Select_OtherQueriesRunOut_LiftsTheCap()
    {
        // Arrange
        Candidate[] candidates = [.. FromQuery("a", 5), .. FromQuery("b", 1)];
        var order = new[] { "a", "b" };

        // Act
        var selected = _cappedSelector.Select(candidates, NoQueries, new Answers(), TestBeliefs.Empty, [], order);

        // Assert
        Assert.Equal(["a 1", "b 1", "a 2", "a 3"], selected.Select(c => c.Title));
    }

    [Fact]
    public void Select_CandidatesWithoutQuery_AreNotCapped()
    {
        // Arrange
        Candidate[] candidates = [.. Enumerable.Range(1, 4).Select(i => Candidates.Create($"Loose {i}", $"https://loose.com/{i}")), .. FromQuery("a", 1)];

        // Act
        var selected = _cappedSelector.Select(candidates, NoQueries, new Answers(), TestBeliefs.Empty, [], ["a"]);

        // Assert
        Assert.Equal(["a 1", "Loose 1", "Loose 2", "Loose 3"], selected.Select(c => c.Title));
    }

    [Fact]
    public void Select_DuplicatesOfACappedQuery_DoNotCountAgainstTheCap()
    {
        // Arrange
        Candidate[] candidates =
        [
            Candidates.Create("Stew", "https://a.com/1") with { Query = "a" },
            Candidates.Create("Stew", "https://b.com/1") with { Query = "a" },
            Candidates.Create("Soup", "https://a.com/2") with { Query = "a" },
        ];

        // Act
        var selected = _cappedSelector.Select(candidates, NoQueries, new Answers(), TestBeliefs.Empty, [], ["a"]);

        // Assert
        Assert.Equal(["Stew", "Soup"], selected.Select(c => c.Title));
    }
}

using Forkcast.Domain.Questions;
using Forkcast.Domain.Quiz;
using Forkcast.Domain.Selection;
using Forkcast.Domain.Tests.Quiz;

namespace Forkcast.Domain.Tests.Selection;

public class CandidateSelectorTests
{
    private static readonly RecipeMatcher Matcher = new();

    private static readonly RelevanceScorer Scorer = new(Matcher);

    private readonly CandidateSelector _selector = new(
        new CandidateValidator(new QuestionCatalog { Questions = [] }),
        new CandidateRanker(Scorer),
        new CandidateDeduplicator(),
        Scorer,
        Matcher,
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
        Matcher,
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
        Matcher,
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
            Matcher,
            new SelectionOptions { BatchSize = 11, MaxCardsPerQuery = 4, MaxCardsPerOption = 11 });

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
            Matcher,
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

    private static readonly QuestionCatalog ProteinCatalog = new()
    {
        Questions =
        [
            new Question
            {
                Id = "main",
                QueryPosition = 1,
                DropOrder = 1,
                AnyPrior = 1,
                Options = [TestQuiz.Option("chickpeas"), TestQuiz.Option("tofu")],
            },
        ],
    };

    private static readonly TasteBelief ChickpeaBelief =
        TestBeliefs.Create(ProteinCatalog, new() { ["main"] = [3, 1, 1] });

    private static CandidateSelector CreateProteinSelector(int maxCardsPerQuery = 10) =>
        new(
            new CandidateValidator(new QuestionCatalog { Questions = [] }),
            new CandidateRanker(Scorer),
            new CandidateDeduplicator(),
            Scorer,
            Matcher,
            new SelectionOptions { BatchSize = 10, MaxCardsPerQuery = maxCardsPerQuery });

    private static IEnumerable<string> Numbered(string title, int first, int count) =>
        Enumerable.Range(first, count).Select(i => $"{title} {i}");

    [Fact]
    public void Select_MoreOfOneOptionThanTheLimit_LeavesRoomForAnother()
    {
        // Arrange
        Candidate[] candidates = [.. Titled("a", "Chickpea", 10), .. Titled("b", "Tofu", 5)];

        // Act
        var selected = CreateProteinSelector().Select(candidates, NoQueries, new Answers(), ChickpeaBelief, []);

        // Assert
        Assert.Equal([.. Numbered("Chickpea", 1, 5), .. Numbered("Tofu", 1, 5)], selected.Select(c => c.Title));
    }

    [Fact]
    public void Select_OnlyTheLimitedOptionFound_FillsTheBatch()
    {
        // Arrange
        Candidate[] candidates = [.. Titled("a", "Chickpea", 12)];

        // Act
        var selected = CreateProteinSelector().Select(candidates, NoQueries, new Answers(), ChickpeaBelief, []);

        // Assert
        Assert.Equal(Numbered("Chickpea", 1, 10), selected.Select(c => c.Title));
    }

    [Fact]
    public void Select_TypedIngredientNamesTheOption_IsNotLimited()
    {
        // Arrange
        Candidate[] candidates =
        [
            .. Titled("a", "Chickpea", 10),
            .. Titled("b", "Tofu", 5).Select(c => c with { Ingredients = ["chickpeas"] }),
        ];
        var answers = new Answers { PositiveIngredients = ["chickpeas"] };

        // Act
        var selected = CreateProteinSelector().Select(candidates, NoQueries, answers, ChickpeaBelief, []);

        // Assert
        Assert.Equal(Numbered("Chickpea", 1, 10), selected.Select(c => c.Title));
    }

    [Fact]
    public void Select_OnlyLimitedRecipesHaveTheTypedIngredient_DoesNotGiveWayToOthers()
    {
        // Arrange
        Candidate[] candidates =
        [
            .. Titled("a", "Chickpea", 10).Select(c => c with { Ingredients = ["spinach"] }),
            .. Titled("b", "Tofu", 5),
        ];
        var answers = new Answers { PositiveIngredients = ["spinach"] };

        // Act
        var selected = CreateProteinSelector().Select(candidates, NoQueries, answers, ChickpeaBelief, []);

        // Assert
        Assert.Equal(Numbered("Chickpea", 1, 10), selected.Select(c => c.Title));
    }

    [Fact]
    public void Select_RecipesNamingNoOption_AreNeverLimited()
    {
        // Arrange
        Candidate[] candidates = [.. Titled("a", "Dinner", 12), .. Titled("b", "Tofu", 5)];
        var belief = TestBeliefs.Create(ProteinCatalog, new() { ["main"] = [1, 1, 3] });

        // Act
        var selected = CreateProteinSelector().Select(candidates, NoQueries, new Answers(), belief, []);

        // Assert
        Assert.Equal(Numbered("Dinner", 1, 10), selected.Select(c => c.Title));
    }

    [Fact]
    public void Select_OneFormatAboveTheLimit_LeavesRoomForAnother()
    {
        // Arrange
        Candidate[] candidates = [.. Titled("a", "Soup", 10), .. Titled("b", "Salad", 5)];
        var belief = TestBeliefs.Create(ScoringCatalog.Create(), new() { ["format"] = [3, 1, 1] });

        // Act
        var selected = CreateProteinSelector().Select(candidates, NoQueries, new Answers(), belief, []);

        // Assert
        Assert.Equal([.. Numbered("Soup", 1, 5), .. Numbered("Salad", 1, 5)], selected.Select(c => c.Title));
    }

    [Fact]
    public void Select_QueryFullAmongRecipesUnderTheOptionLimit_StillCapsTheQuery()
    {
        // Arrange
        Candidate[] candidates = [.. Titled("a", "Chickpea", 8), .. Titled("b", "Tofu", 5), .. Titled("c", "Dinner", 5), .. Titled("d", "Supper", 5)];
        var belief = TestBeliefs.Create(ProteinCatalog, new() { ["main"] = [11, 10, 10] });

        // Act
        var selected = CreateProteinSelector(maxCardsPerQuery: 3)
            .Select(candidates, NoQueries, new Answers(), belief, [], ["a", "b", "c", "d"]);

        // Assert
        Assert.Equal(3, selected.Count(c => c.Query == "a"));
        Assert.Equal(3, selected.Count(c => c.Query == "b"));
    }
}

using Forkcast.Domain;
using Forkcast.Infrastructure.Search.Web;

namespace Forkcast.Infrastructure.Search.Tests.Web;

public class WebRecipeSourceTests
{
    private static WebRecipeSource CreateSource(StubPageFetcher fetcher, params string[] urls) =>
        CreateSource(fetcher, new StubSearchProvider(_ => urls));

    private static WebRecipeSource CreateSource(StubPageFetcher fetcher, ISearchProvider provider) =>
        new(provider, fetcher, new JsonLdRecipeExtractor(), new SearchOptions { MaxPages = 3 });

    private static FetchedPage RecipePage(Uri url) =>
        new(url, $$"""
            <script type="application/ld+json">{ "@type": "Recipe", "name": "{{url.AbsolutePath}}", "totalTime": "PT30M" }</script>
            """);

    [Fact]
    public async Task SearchAsync_PagesFinishOutOfOrder_KeepsSearchOrder()
    {
        // Arrange
        var fetcher = new StubPageFetcher(async url =>
        {
            await Task.Delay(url.AbsolutePath == "/1" ? 100 : 0);
            return RecipePage(url);
        });
        var source = CreateSource(fetcher, "https://a.com/1", "https://a.com/2", "https://a.com/3");

        // Act
        var candidates = await source.SearchAsync(["stew"], []);

        // Assert
        Assert.Equal(["/1", "/2", "/3"], candidates.Select(c => c.Title));
    }

    [Fact]
    public async Task SearchAsync_FailedAndRecipelessPages_SkipsThem()
    {
        // Arrange
        var fetcher = new StubPageFetcher(url => Task.FromResult(url.AbsolutePath switch
        {
            "/1" => null,
            "/2" => new FetchedPage(url, "<p>no recipe</p>"),
            _ => RecipePage(url),
        }));
        var source = CreateSource(fetcher, "https://a.com/1", "https://a.com/2", "https://a.com/3");

        // Act
        var candidates = await source.SearchAsync(["stew"], []);

        // Assert
        Assert.Equal("/3", Assert.Single(candidates).Title);
    }

    [Fact]
    public async Task SearchAsync_MoreResultsThanMaxPages_FetchesOnlyMaxPages()
    {
        // Arrange
        var fetcher = new StubPageFetcher(url => Task.FromResult<FetchedPage?>(RecipePage(url)));
        var source = CreateSource(fetcher, "https://a.com/1", "https://a.com/2", "https://a.com/3", "https://a.com/4");

        // Act
        var candidates = await source.SearchAsync(["stew"], []);

        // Assert
        Assert.Equal(3, candidates.Count);
        Assert.DoesNotContain(fetcher.Requested, u => u.AbsolutePath == "/4");
    }

    [Fact]
    public async Task SearchAsync_RedirectedPage_UsesFinalUrl()
    {
        // Arrange
        var finalUrl = new Uri("https://b.com/final");
        var fetcher = new StubPageFetcher(_ => Task.FromResult<FetchedPage?>(RecipePage(finalUrl)));
        var source = CreateSource(fetcher, "https://a.com/1");

        // Act
        var candidates = await source.SearchAsync(["stew"], []);

        // Assert
        Assert.Equal(finalUrl, Assert.Single(candidates).Url);
    }

    [Fact]
    public async Task SearchAsync_NoSearchResults_ReturnsEmpty()
    {
        // Arrange
        var fetcher = new StubPageFetcher(url => Task.FromResult<FetchedPage?>(RecipePage(url)));
        var source = CreateSource(fetcher);

        // Act
        var candidates = await source.SearchAsync(["stew"], []);

        // Assert
        Assert.Empty(candidates);
    }

    [Fact]
    public async Task SearchAsync_ExcludedUrls_SkipsThemBeforeApplyingMaxPages()
    {
        // Arrange
        var fetcher = new StubPageFetcher(url => Task.FromResult<FetchedPage?>(RecipePage(url)));
        var source = CreateSource(fetcher, "https://a.com/1", "https://a.com/2", "https://a.com/3", "https://a.com/4");
        Uri[] excluded = [new("http://www.a.com/1/")];

        // Act
        var candidates = await source.SearchAsync(["stew"], excluded);

        // Assert
        Assert.Equal(["/2", "/3", "/4"], candidates.Select(c => c.Title));
    }

    [Fact]
    public async Task SearchAsync_QueriesWithSameResults_FetchesEachPageOnce()
    {
        // Arrange
        var fetcher = new StubPageFetcher(url => Task.FromResult<FetchedPage?>(RecipePage(url)));
        var source = CreateSource(fetcher, "https://a.com/1", "https://a.com/2");

        // Act
        var candidates = await source.SearchAsync(["stew", "soup"], []);

        // Assert
        Assert.Equal(2, candidates.Count);
        Assert.Equal(2, fetcher.Requested.Count);
    }

    [Fact]
    public async Task SearchAsync_SeveralQueries_TakesResultsFromEachInTurn()
    {
        // Arrange
        var fetcher = new StubPageFetcher(url => Task.FromResult<FetchedPage?>(RecipePage(url)));
        var provider = new StubSearchProvider(query => [$"https://a.com/{query}/1", $"https://a.com/{query}/2"]);
        var source = CreateSource(fetcher, provider);

        // Act
        var candidates = await source.SearchAsync(["stew", "soup"], []);

        // Assert
        Assert.Equal(["/stew/1", "/soup/1", "/stew/2"], candidates.Select(c => c.Title));
    }

    [Theory]
    [InlineData("", 0)]
    [InlineData(", \"recipeIngredient\": \"lentils, tahini, lemon\"", 0)]
    [InlineData(", \"recipeIngredient\": [\"lentils\", \"tahini\"]", 1)]
    [InlineData(", \"totalTime\": \"PT30M\"", 1)]
    public async Task SearchAsync_RecipeWithSparseData_SkipsCollectionPages(string properties, int expectedCount)
    {
        // Arrange
        var fetcher = new StubPageFetcher(url => Task.FromResult<FetchedPage?>(new FetchedPage(url, $$"""
            <script type="application/ld+json">{ "@type": "Recipe", "name": "Lentils"{{properties}} }</script>
            """)));
        var source = CreateSource(fetcher, "https://a.com/lentils");

        // Act
        var candidates = await source.SearchAsync(["stew"], []);

        // Assert
        Assert.Equal(expectedCount, candidates.Count);
    }

    [Fact]
    public async Task SearchAsync_NoResultsAndFailedEngines_Throws()
    {
        // Arrange
        var fetcher = new StubPageFetcher(url => Task.FromResult<FetchedPage?>(RecipePage(url)));
        var source = CreateSource(fetcher, new StubSearchProvider(_ => [], "duckduckgo CAPTCHA"));

        // Act
        var exception = await Record.ExceptionAsync(() => source.SearchAsync(["stew", "soup"], []));

        // Assert
        Assert.Contains("duckduckgo CAPTCHA", Assert.IsType<RecipeSearchException>(exception).Message);
    }

    [Fact]
    public async Task SearchAsync_SomeResultsDespiteFailedEngine_ReturnsCandidates()
    {
        // Arrange
        var fetcher = new StubPageFetcher(url => Task.FromResult<FetchedPage?>(RecipePage(url)));
        var provider = new StubSearchProvider(
            query => query == "stew" ? ["https://a.com/1"] : [], "duckduckgo CAPTCHA");
        var source = CreateSource(fetcher, provider);

        // Act
        var candidates = await source.SearchAsync(["stew", "soup"], []);

        // Assert
        Assert.Single(candidates);
    }

    [Fact]
    public async Task SearchAsync_AllResultsExcludedAndFailedEngine_ReturnsEmpty()
    {
        // Arrange
        var fetcher = new StubPageFetcher(url => Task.FromResult<FetchedPage?>(RecipePage(url)));
        var source = CreateSource(fetcher, new StubSearchProvider(_ => ["https://a.com/1"], "duckduckgo CAPTCHA"));
        Uri[] excluded = [new("https://a.com/1")];

        // Act
        var candidates = await source.SearchAsync(["stew"], excluded);

        // Assert
        Assert.Empty(candidates);
    }

    [Fact]
    public async Task SearchAsync_UrlFoundBySeveralQueries_TagsItWithTheFirstInInterleaveOrder()
    {
        // Arrange
        var fetcher = new StubPageFetcher(url => Task.FromResult<FetchedPage?>(RecipePage(url)));
        var provider = new StubSearchProvider(q => q switch
        {
            "stew" => ["https://a.com/1", "https://a.com/shared"],
            _ => ["https://a.com/shared", "https://a.com/2"],
        });
        var source = new WebRecipeSource(provider, fetcher, new JsonLdRecipeExtractor(), new SearchOptions { MaxPages = 10 });

        // Act
        var candidates = await source.SearchAsync(["stew", "curry"], []);

        // Assert
        Assert.Equal(
            [("/1", "stew"), ("/shared", "curry"), ("/2", "curry")],
            candidates.Select(c => (c.Title, c.Query)));
    }
}

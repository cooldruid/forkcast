using Forkcast.Infrastructure.Search.Web;

namespace Forkcast.Infrastructure.Search.Tests.Web;

public class JsonLdRecipeExtractorTests
{
    private static readonly Uri PageUrl = new("https://example.com/recipes/dish/");

    private readonly JsonLdRecipeExtractor _extractor = new();

    private static string Fixture(string name) =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "JsonLd", name));

    private static string Page(string jsonLd, string type = "application/ld+json") =>
        $"""<html><head><script type="{type}">{jsonLd}</script></head><body></body></html>""";

    [Fact]
    public void Extract_SingleRecipeObject_MapsAllFields()
    {
        // Arrange
        var html = Fixture("single-object.html");

        // Act
        var candidate = _extractor.Extract(html, PageUrl);

        // Assert
        Assert.NotNull(candidate);
        Assert.Equal("Weeknight Chicken Curry", candidate.Title);
        Assert.Equal(PageUrl, candidate.Url);
        Assert.Equal(new Uri("https://example.com/img/curry.jpg"), candidate.ImageUrl);
        Assert.Equal(TimeSpan.FromMinutes(45), candidate.TotalTime);
        Assert.Equal(["500 g chicken thighs", "1 onion, diced", "2 tbsp curry paste"], candidate.Ingredients!);
        Assert.Equal(["Indian"], candidate.Cuisine!);
        Assert.Equal(["Main course"], candidate.Category!);
        Assert.Equal(["curry", "chicken", "weeknight"], candidate.Keywords!);
    }

    [Fact]
    public void Extract_TopLevelArrayWithTypeArrayAndImageArray_FindsRecipeAndUsesFirstImage()
    {
        // Arrange
        var html = Fixture("top-level-array.html");

        // Act
        var candidate = _extractor.Extract(html, PageUrl);

        // Assert
        Assert.NotNull(candidate);
        Assert.Equal("Tomato Basil Soup", candidate.Title);
        Assert.Equal(new Uri("https://example.com/img/soup-16x9.jpg"), candidate.ImageUrl);
        Assert.Equal(TimeSpan.FromMinutes(35), candidate.TotalTime);
        Assert.Equal(["Soup", "Starter"], candidate.Category!);
        Assert.Null(candidate.Cuisine);
        Assert.Null(candidate.Keywords);
    }

    [Fact]
    public void Extract_YoastGraphWithImageReference_ResolvesImageFromGraph()
    {
        // Arrange
        var html = Fixture("yoast-graph.html");

        // Act
        var candidate = _extractor.Extract(html, PageUrl);

        // Assert
        Assert.NotNull(candidate);
        Assert.Equal("The Best Lasagna", candidate.Title);
        Assert.Equal(new Uri("https://example.com/wp-content/uploads/lasagna.jpg"), candidate.ImageUrl);
        Assert.Equal(TimeSpan.FromMinutes(90), candidate.TotalTime);
        Assert.Equal(["Italian"], candidate.Cuisine!);
        Assert.Equal(["lasagna", "pasta bake", "beef"], candidate.Keywords!);
    }

    [Fact]
    public void Extract_ImageObjectAndFullSchemaOrgTypeUrl_MapsRecipe()
    {
        // Arrange
        var html = Fixture("image-object.html");

        // Act
        var candidate = _extractor.Extract(html, PageUrl);

        // Assert
        Assert.NotNull(candidate);
        Assert.Equal("Greek Salad", candidate.Title);
        Assert.Equal(new Uri("https://example.com/img/salad.jpg"), candidate.ImageUrl);
        Assert.Equal(TimeSpan.FromMinutes(15), candidate.TotalTime);
    }

    [Fact]
    public void Extract_MalformedBlockBeforeValidBlock_UsesValidBlock()
    {
        // Arrange
        var html = Fixture("malformed-then-valid.html");

        // Act
        var candidate = _extractor.Extract(html, PageUrl);

        // Assert
        Assert.NotNull(candidate);
        Assert.Equal("Pancakes", candidate.Title);
        Assert.Equal(TimeSpan.FromMinutes(20), candidate.TotalTime);
    }

    [Theory]
    [InlineData("no-recipe.html")]
    [InlineData("no-json-ld.html")]
    public void Extract_PageWithoutRecipe_ReturnsNull(string fixture)
    {
        // Arrange
        var html = Fixture(fixture);

        // Act
        var candidate = _extractor.Extract(html, PageUrl);

        // Assert
        Assert.Null(candidate);
    }

    [Fact]
    public void Extract_RecipeUnderMainEntity_FindsRecipe()
    {
        // Arrange
        var html = Page("""
            { "@type": "WebPage", "mainEntity": { "@type": "Recipe", "name": "Risotto" } }
            """);

        // Act
        var candidate = _extractor.Extract(html, PageUrl);

        // Assert
        Assert.NotNull(candidate);
        Assert.Equal("Risotto", candidate.Title);
    }

    [Fact]
    public void Extract_ScriptTypeWithParametersAndMixedCase_AcceptsBlock()
    {
        // Arrange
        var html = Page(
            """{ "@type": "Recipe", "name": "Risotto" }""",
            type: "Application/LD+JSON; charset=utf-8");

        // Act
        var candidate = _extractor.Extract(html, PageUrl);

        // Assert
        Assert.NotNull(candidate);
        Assert.Equal("Risotto", candidate.Title);
    }

    [Fact]
    public void Extract_CDataWrappedBlock_AcceptsBlock()
    {
        // Arrange
        var html = Page("""
            //<![CDATA[
            { "@type": "Recipe", "name": "Risotto" }
            //]]>
            """);

        // Act
        var candidate = _extractor.Extract(html, PageUrl);

        // Assert
        Assert.NotNull(candidate);
        Assert.Equal("Risotto", candidate.Title);
    }

    [Fact]
    public void Extract_RecipeWithoutName_ReturnsNull()
    {
        // Arrange
        var html = Page("""{ "@type": "Recipe", "totalTime": "PT10M" }""");

        // Act
        var candidate = _extractor.Extract(html, PageUrl);

        // Assert
        Assert.Null(candidate);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("<html><body>not even close")]
    public void Extract_EmptyOrJunkHtml_ReturnsNull(string html)
    {
        // Arrange
        var pageUrl = PageUrl;

        // Act
        var candidate = _extractor.Extract(html, pageUrl);

        // Assert
        Assert.Null(candidate);
    }

    [Fact]
    public void Extract_JsonLdUrlDiffersFromPage_UsesFetchedPageUrl()
    {
        // Arrange
        var html = Page("""
            { "@type": "Recipe", "name": "Risotto", "url": "/some/other/path" }
            """);

        // Act
        var candidate = _extractor.Extract(html, PageUrl);

        // Assert
        Assert.NotNull(candidate);
        Assert.Equal(PageUrl, candidate.Url);
    }

    [Fact]
    public void Extract_HtmlEntitiesAndExtraWhitespaceInName_DecodesAndCollapses()
    {
        // Arrange
        var html = Page("""
            { "@type": "Recipe", "name": "Mac &amp; Cheese &#39;n&#39;   More " }
            """);

        // Act
        var candidate = _extractor.Extract(html, PageUrl);

        // Assert
        Assert.NotNull(candidate);
        Assert.Equal("Mac & Cheese 'n' More", candidate.Title);
    }

    [Theory]
    [InlineData("\"https://cdn.example.com/a.jpg\"", "https://cdn.example.com/a.jpg")]
    [InlineData("\"/img/a.jpg\"", "https://example.com/img/a.jpg")]
    [InlineData("[\"\", \"https://cdn.example.com/b.jpg\"]", "https://cdn.example.com/b.jpg")]
    [InlineData("[{\"@type\":\"ImageObject\",\"url\":\"https://cdn.example.com/c.jpg\"}]", "https://cdn.example.com/c.jpg")]
    [InlineData("{\"@type\":\"ImageObject\",\"contentUrl\":\"https://cdn.example.com/d.jpg\"}", "https://cdn.example.com/d.jpg")]
    [InlineData("\"data:image/png;base64,AAAA\"", null)]
    [InlineData("{\"@id\":\"#unknown\"}", null)]
    public void Extract_ImageShape_ReturnsFirstUsableHttpImageUrl(string imageJson, string? expectedUrl)
    {
        // Arrange
        var html = Page($$"""{ "@type": "Recipe", "name": "X", "image": {{imageJson}} }""");
        var expected = expectedUrl is null ? null : new Uri(expectedUrl);

        // Act
        var candidate = _extractor.Extract(html, PageUrl);

        // Assert
        Assert.NotNull(candidate);
        Assert.Equal(expected, candidate.ImageUrl);
    }

    [Theory]
    [InlineData("\"totalTime\": \"PT1H15M\"", 75)]
    [InlineData("\"totalTime\": \"P0DT0H40M\"", 40)]
    [InlineData("\"prepTime\": \"PT5M\", \"cookTime\": \"PT10M\"", 15)]
    [InlineData("\"cookTime\": \"PT10M\"", 10)]
    [InlineData("\"totalTime\": \"PT0S\", \"prepTime\": \"PT5M\", \"cookTime\": \"PT5M\"", 10)]
    [InlineData("\"totalTime\": \"30 mins\", \"cookTime\": \"PT20M\"", 20)]
    [InlineData("\"totalTime\": \"30 mins\"", null)]
    [InlineData("\"recipeYield\": \"4\"", null)]
    public void Extract_TimeProperties_ReturnsTotalOrPrepPlusCook(string timesJson, int? expectedMinutes)
    {
        // Arrange
        var html = Page($$"""{ "@type": "Recipe", "name": "X", {{timesJson}} }""");
        var expected = expectedMinutes is null ? (TimeSpan?)null : TimeSpan.FromMinutes(expectedMinutes.Value);

        // Act
        var candidate = _extractor.Extract(html, PageUrl);

        // Assert
        Assert.NotNull(candidate);
        Assert.Equal(expected, candidate.TotalTime);
    }

    [Fact]
    public void Extract_IngredientsAsSingleString_SplitsOnLinesNotCommas()
    {
        // Arrange
        var html = Page("""
            { "@type": "Recipe", "name": "X", "recipeIngredient": "1 onion, diced\n2 cloves garlic" }
            """);

        // Act
        var candidate = _extractor.Extract(html, PageUrl);

        // Assert
        Assert.NotNull(candidate);
        Assert.Equal(["1 onion, diced", "2 cloves garlic"], candidate.Ingredients!);
    }

    [Fact]
    public void Extract_LegacyIngredientsProperty_UsesItAsFallback()
    {
        // Arrange
        var html = Page("""{ "@type": "Recipe", "name": "X", "ingredients": ["2 eggs"] }""");

        // Act
        var candidate = _extractor.Extract(html, PageUrl);

        // Assert
        Assert.NotNull(candidate);
        Assert.Equal(["2 eggs"], candidate.Ingredients!);
    }

    [Fact]
    public void Extract_CommaSeparatedCuisine_SplitsTrimsAndDeduplicates()
    {
        // Arrange
        var html = Page("""
            { "@type": "Recipe", "name": "X", "recipeCuisine": "Italian, Mediterranean,, italian" }
            """);

        // Act
        var candidate = _extractor.Extract(html, PageUrl);

        // Assert
        Assert.NotNull(candidate);
        Assert.Equal(["Italian", "Mediterranean"], candidate.Cuisine!);
    }

    [Fact]
    public void Extract_EmptyKeywordsAndIngredients_ReturnsNullLists()
    {
        // Arrange
        var html = Page("""
            { "@type": "Recipe", "name": "X", "keywords": "", "recipeIngredient": [] }
            """);

        // Act
        var candidate = _extractor.Extract(html, PageUrl);

        // Assert
        Assert.NotNull(candidate);
        Assert.Null(candidate.Keywords);
        Assert.Null(candidate.Ingredients);
    }

    [Fact]
    public void Extract_InvalidUnicodeEscapeInName_ReturnsNull()
    {
        // Arrange
        var html = Page("""{ "@type": "Recipe", "name": "\ud800" }""");

        // Act
        var candidate = _extractor.Extract(html, PageUrl);

        // Assert
        Assert.Null(candidate);
    }
}

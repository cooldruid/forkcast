using Forkcast.Domain;
using Forkcast.Integration.Web;

namespace Forkcast.Integration.Tests.Web;

public class JsonLdRecipeExtractorTests
{
    private static readonly Uri PageUrl = new("https://example.com/recipes/dish/");

    private readonly JsonLdRecipeExtractor _extractor = new();

    private static string Fixture(string name) =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "JsonLd", name));

    private static string Page(string jsonLd, string type = "application/ld+json") =>
        $"""<html><head><script type="{type}">{jsonLd}</script></head><body></body></html>""";

    private Candidate ExtractRequired(string html)
    {
        var candidate = _extractor.Extract(html, PageUrl);
        Assert.NotNull(candidate);
        return candidate;
    }

    [Fact]
    public void Single_object_maps_every_field()
    {
        var candidate = ExtractRequired(Fixture("single-object.html"));

        Assert.Equal("Weeknight Chicken Curry", candidate.Title);
        Assert.Equal(PageUrl, candidate.Url);
        Assert.Equal(RecipeSourceKind.Web, candidate.Source);
        Assert.Equal(new Uri("https://example.com/img/curry.jpg"), candidate.ImageUrl);
        Assert.Equal(TimeSpan.FromMinutes(45), candidate.TotalTime);
        Assert.Equal(["500 g chicken thighs", "1 onion, diced", "2 tbsp curry paste"], candidate.Ingredients!);
        Assert.Equal(["Indian"], candidate.Cuisine!);
        Assert.Equal(["Main course"], candidate.Category!);
        Assert.Equal(["curry", "chicken", "weeknight"], candidate.Keywords!);
    }

    [Fact]
    public void Top_level_array_with_type_array_and_image_array()
    {
        var candidate = ExtractRequired(Fixture("top-level-array.html"));

        Assert.Equal("Tomato Basil Soup", candidate.Title);
        Assert.Equal(new Uri("https://example.com/img/soup-16x9.jpg"), candidate.ImageUrl);
        Assert.Equal(TimeSpan.FromMinutes(35), candidate.TotalTime);
        Assert.Equal(["Soup", "Starter"], candidate.Category!);
        Assert.Null(candidate.Cuisine);
        Assert.Null(candidate.Keywords);
    }

    [Fact]
    public void Yoast_graph_resolves_image_reference()
    {
        var candidate = ExtractRequired(Fixture("yoast-graph.html"));

        Assert.Equal("The Best Lasagna", candidate.Title);
        Assert.Equal(new Uri("https://example.com/wp-content/uploads/lasagna.jpg"), candidate.ImageUrl);
        Assert.Equal(TimeSpan.FromMinutes(90), candidate.TotalTime);
        Assert.Equal(["Italian"], candidate.Cuisine!);
        Assert.Equal(["lasagna", "pasta bake", "beef"], candidate.Keywords!);
    }

    [Fact]
    public void Image_object_and_full_schema_org_type_url()
    {
        var candidate = ExtractRequired(Fixture("image-object.html"));

        Assert.Equal("Greek Salad", candidate.Title);
        Assert.Equal(new Uri("https://example.com/img/salad.jpg"), candidate.ImageUrl);
        Assert.Equal(TimeSpan.FromMinutes(15), candidate.TotalTime);
    }

    [Fact]
    public void Malformed_block_is_skipped_and_next_block_is_used()
    {
        var candidate = ExtractRequired(Fixture("malformed-then-valid.html"));

        Assert.Equal("Pancakes", candidate.Title);
        Assert.Equal(TimeSpan.FromMinutes(20), candidate.TotalTime);
    }

    [Theory]
    [InlineData("no-recipe.html")]
    [InlineData("no-json-ld.html")]
    public void Page_without_recipe_returns_null(string fixture) =>
        Assert.Null(_extractor.Extract(Fixture(fixture), PageUrl));

    [Fact]
    public void Recipe_nested_under_mainEntity_is_found() =>
        Assert.Equal("Risotto", ExtractRequired(Page("""
            { "@type": "WebPage", "mainEntity": { "@type": "Recipe", "name": "Risotto" } }
            """)).Title);

    [Fact]
    public void Script_type_with_parameters_and_casing_is_accepted() =>
        Assert.Equal("Risotto", ExtractRequired(Page(
            """{ "@type": "Recipe", "name": "Risotto" }""",
            type: "Application/LD+JSON; charset=utf-8")).Title);

    [Fact]
    public void CData_wrapped_block_is_accepted() =>
        Assert.Equal("Risotto", ExtractRequired(Page("""
            { "@type": "Recipe", "name": "Risotto" }
            """)).Title);

    [Fact]
    public void Recipe_without_name_returns_null() =>
        Assert.Null(_extractor.Extract(Page("""{ "@type": "Recipe", "totalTime": "PT10M" }"""), PageUrl));

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("<html><body>not even close")]
    public void Empty_or_junk_html_returns_null(string html) =>
        Assert.Null(_extractor.Extract(html, PageUrl));

    [Fact]
    public void Url_is_the_fetched_page_not_the_json_ld_url() =>
        Assert.Equal(PageUrl, ExtractRequired(Page("""
            { "@type": "Recipe", "name": "Risotto", "url": "/some/other/path" }
            """)).Url);

    [Fact]
    public void Html_entities_in_text_are_decoded() =>
        Assert.Equal("Mac & Cheese 'n' More", ExtractRequired(Page("""
            { "@type": "Recipe", "name": "Mac &amp; Cheese &#39;n&#39;   More " }
            """)).Title);

    [Theory]
    [InlineData("\"https://cdn.example.com/a.jpg\"", "https://cdn.example.com/a.jpg")]
    [InlineData("\"/img/a.jpg\"", "https://example.com/img/a.jpg")]
    [InlineData("[\"\", \"https://cdn.example.com/b.jpg\"]", "https://cdn.example.com/b.jpg")]
    [InlineData("[{\"@type\":\"ImageObject\",\"url\":\"https://cdn.example.com/c.jpg\"}]", "https://cdn.example.com/c.jpg")]
    [InlineData("{\"@type\":\"ImageObject\",\"contentUrl\":\"https://cdn.example.com/d.jpg\"}", "https://cdn.example.com/d.jpg")]
    [InlineData("\"data:image/png;base64,AAAA\"", null)]
    [InlineData("{\"@id\":\"#unknown\"}", null)]
    public void Image_shapes(string imageJson, string? expected) =>
        Assert.Equal(
            expected is null ? null : new Uri(expected),
            ExtractRequired(Page($$"""{ "@type": "Recipe", "name": "X", "image": {{imageJson}} }""")).ImageUrl);

    [Theory]
    [InlineData("\"totalTime\": \"PT1H15M\"", 75)]
    [InlineData("\"totalTime\": \"P0DT0H40M\"", 40)]
    [InlineData("\"prepTime\": \"PT5M\", \"cookTime\": \"PT10M\"", 15)]
    [InlineData("\"cookTime\": \"PT10M\"", 10)]
    [InlineData("\"totalTime\": \"PT0S\", \"prepTime\": \"PT5M\", \"cookTime\": \"PT5M\"", 10)]
    [InlineData("\"totalTime\": \"30 mins\", \"cookTime\": \"PT20M\"", 20)]
    [InlineData("\"totalTime\": \"30 mins\"", null)]
    [InlineData("\"recipeYield\": \"4\"", null)]
    public void Duration_rules(string timesJson, int? expectedMinutes) =>
        Assert.Equal(
            expectedMinutes is null ? null : TimeSpan.FromMinutes(expectedMinutes.Value),
            ExtractRequired(Page($$"""{ "@type": "Recipe", "name": "X", {{timesJson}} }""")).TotalTime);

    [Fact]
    public void Ingredients_as_single_string_are_split_on_lines_not_commas() =>
        Assert.Equal(
            ["1 onion, diced", "2 cloves garlic"],
            ExtractRequired(Page("""
                { "@type": "Recipe", "name": "X", "recipeIngredient": "1 onion, diced\n2 cloves garlic" }
                """)).Ingredients!);

    [Fact]
    public void Legacy_ingredients_property_is_used_as_fallback() =>
        Assert.Equal(
            ["2 eggs"],
            ExtractRequired(Page("""{ "@type": "Recipe", "name": "X", "ingredients": ["2 eggs"] }""")).Ingredients!);

    [Fact]
    public void Comma_lists_are_split_trimmed_and_deduplicated() =>
        Assert.Equal(
            ["Italian", "Mediterranean"],
            ExtractRequired(Page("""
                { "@type": "Recipe", "name": "X", "recipeCuisine": "Italian, Mediterranean,, italian" }
                """)).Cuisine!);

    [Fact]
    public void Empty_lists_are_null_not_empty() =>
        Assert.Null(ExtractRequired(Page("""
            { "@type": "Recipe", "name": "X", "keywords": "", "recipeIngredient": [] }
            """)).Keywords);
}

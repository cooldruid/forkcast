using System.Text;
using System.Text.Json;
using Forkcast.Api.Questions;

namespace Forkcast.Api.Tests.Questions;

public class QuestionCatalogLoaderTests
{
    private const string ValidJson = """
        { "questions": [{ "id": "a", "queryPosition": 1, "dropOrder": 1, "options": [{ "id": "x", "label": "X", "terms": ["x"] }] }] }
        """;

    private static MemoryStream ToStream(string json) => new(Encoding.UTF8.GetBytes(json));

    [Fact]
    public void Parse_ValidJson_ReturnsCatalog()
    {
        // Arrange
        using var json = ToStream(ValidJson);

        // Act
        var catalog = QuestionCatalogLoader.Parse(json);

        // Assert
        Assert.Empty(catalog.BaseTerms);
        Assert.Equal(["x"], Assert.Single(Assert.Single(catalog.Questions).Options).Terms);
    }

    [Theory]
    [InlineData("\"label\": \"X\", ", "")]
    [InlineData("\"label\": \"X\"", "\"label\": null")]
    [InlineData("\"id\": \"a\"", "\"id\": \"a\", \"txet\": \"A\"")]
    public void Parse_MissingPropertyNullOrTypo_ThrowsJsonException(string original, string replacement)
    {
        // Arrange
        using var json = ToStream(ValidJson.Replace(original, replacement));

        // Act
        var exception = Record.Exception(() => QuestionCatalogLoader.Parse(json));

        // Assert
        Assert.IsType<JsonException>(exception);
    }

    [Fact]
    public void Parse_InvalidCatalog_ThrowsInvalidDataExceptionWithReason()
    {
        // Arrange
        using var json = ToStream("""{ "questions": [] }""");

        // Act
        var exception = Record.Exception(() => QuestionCatalogLoader.Parse(json));

        // Assert
        Assert.Contains("At least one question", Assert.IsType<InvalidDataException>(exception).Message);
    }

    [Fact]
    public void Parse_JsonWithBaseTerms_ReturnsThem()
    {
        // Arrange
        using var json = ToStream(ValidJson.Replace("{ \"questions\"", "{ \"baseTerms\": [\"vegan\"], \"questions\""));

        // Act
        var catalog = QuestionCatalogLoader.Parse(json);

        // Assert
        Assert.Equal(["vegan"], catalog.BaseTerms);
    }

    [Fact]
    public void Load_ShippedConfig_ReturnsCatalogWithTraitQuestions()
    {
        // Arrange
        var path = Path.Combine(AppContext.BaseDirectory, "questions.json");

        // Act
        var catalog = QuestionCatalogLoader.Load(path);

        // Assert
        Assert.Equal(["format", "cuisine", "main", "time"], catalog.Questions.Select(q => q.Id));
        Assert.NotEmpty(catalog.TraitQuestions);
    }

    [Fact]
    public void Parse_JsonWithTraitsAndTraitQuestions_ReturnsThem()
    {
        // Arrange
        using var json = ToStream("""
            {
              "questions": [{ "id": "a", "queryPosition": 1, "dropOrder": 1, "anyPrior": 2, "effort": 3,
                "options": [{ "id": "x", "label": "X", "text": "Ex?", "terms": ["x"], "prior": 0.5, "traits": { "warm": 0.9 } }] }],
              "traitQuestions": [{ "id": "warm", "text": "Warm?", "trait": "warm" }]
            }
            """);

        // Act
        var catalog = QuestionCatalogLoader.Parse(json);

        // Assert
        var question = Assert.Single(catalog.Questions);
        var option = Assert.Single(question.Options);
        Assert.Equal((2.0, 3.0), (question.AnyPrior, question.Effort));
        Assert.Equal(0.5, option.Prior);
        Assert.Equal("Ex?", option.Text);
        Assert.Equal(0.9, option.Traits["warm"]);
        Assert.Equal("warm", Assert.Single(catalog.TraitQuestions).Trait);
    }
}

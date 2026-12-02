using System.Text;
using System.Text.Json;
using Forkcast.Api.Questions;

namespace Forkcast.Api.Tests.Questions;

public class QuestionCatalogLoaderTests
{
    private const string ValidJson = """
        { "questions": [{ "id": "a", "text": "A", "queryPosition": 1, "dropOrder": 1, "options": [{ "id": "x", "label": "X", "terms": ["x"] }] }] }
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
    [InlineData("\"text\": \"A\", ", "")]
    [InlineData("\"text\": \"A\"", "\"text\": null")]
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
}

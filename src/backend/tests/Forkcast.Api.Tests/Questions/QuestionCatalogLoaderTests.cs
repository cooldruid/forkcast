using System.Text.Json;
using Forkcast.Api.Questions;

namespace Forkcast.Api.Tests.Questions;

public sealed class QuestionCatalogLoaderTests : IDisposable
{
    private const string Dimensions = """
        [{ "id": "main", "queryPosition": 1, "dropOrder": 1 }]
        """;

    private const string Options = """
        [{ "id": "x", "label": "X", "terms": ["x"] }]
        """;

    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("forkcast-catalog-tests-");

    public void Dispose() => _directory.Delete(recursive: true);

    private void Write(string name, string json)
    {
        var path = Path.Combine(_directory.FullName, name);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, json);
    }

    private void WriteCatalog(string dimensions = Dimensions, string traits = "[]")
    {
        Write("dimensions.json", dimensions);
        Write("traits.json", traits);
    }

    private string LoadError() =>
        Assert.IsType<InvalidDataException>(Record.Exception(() => QuestionCatalogLoader.Load(_directory.FullName))).Message;

    [Fact]
    public void Load_OneFilePerDimension_ReturnsCatalog()
    {
        // Arrange
        WriteCatalog();
        Write("main.json", Options);
        Write("README.md", "# Catalog");

        // Act
        var catalog = QuestionCatalogLoader.Load(_directory.FullName);

        // Assert
        Assert.Equal(["x"], Assert.Single(Assert.Single(catalog.Questions).Options).Terms);
    }

    [Fact]
    public void Load_DimensionFolder_ReturnsOptionsInFileNameOrder()
    {
        // Arrange
        WriteCatalog();
        Write("main/c.json", Options.Replace("\"x\"", "\"third\""));
        Write("main/a.json", Options.Replace("\"x\"", "\"first\""));
        Write("main/b.json", Options.Replace("\"x\"", "\"second\""));

        // Act
        var catalog = QuestionCatalogLoader.Load(_directory.FullName);

        // Assert
        Assert.Equal(["first", "second", "third"], Assert.Single(catalog.Questions).Options.Select(o => o.Id));
    }

    [Fact]
    public void Load_AllFields_ReturnsThem()
    {
        // Arrange
        WriteCatalog(
            """[{ "id": "main", "queryPosition": 1, "dropOrder": 1, "anyPrior": 2, "alwaysAsk": true, "matchIngredients": true }]""",
            """[{ "id": "warm", "text": "Warm?", "trait": "warm" }]""");
        Write("main.json", """
            [{ "id": "x", "label": "X", "text": "Ex?", "terms": ["x"], "prior": 0.5, "maxMinutes": 20, "traits": { "warm": 0.9 } }]
            """);

        // Act
        var catalog = QuestionCatalogLoader.Load(_directory.FullName);

        // Assert
        var question = Assert.Single(catalog.Questions);
        var option = Assert.Single(question.Options);
        Assert.Equal(2.0, question.AnyPrior);
        Assert.True(question.AlwaysAsk);
        Assert.True(question.MatchIngredients);
        Assert.Equal("Ex?", option.Text);
        Assert.Equal(0.5, option.Prior);
        Assert.Equal(20, option.MaxMinutes);
        Assert.Equal(0.9, option.Traits["warm"]);
        Assert.Equal("warm", Assert.Single(catalog.TraitQuestions).Trait);
    }

    [Fact]
    public void Load_DimensionWithFileAndFolder_ThrowsNamingBoth()
    {
        // Arrange
        WriteCatalog();
        Write("main.json", Options);
        Write("main/a.json", Options);

        // Act
        var error = LoadError();

        // Assert
        Assert.Contains("'main'", error);
        Assert.Contains(Path.Combine(_directory.FullName, "main.json"), error);
        Assert.Contains($"folder '{Path.Combine(_directory.FullName, "main")}'", error);
    }

    [Fact]
    public void Load_DimensionWithoutFileOrFolder_ThrowsNamingTheFile()
    {
        // Arrange
        WriteCatalog();

        // Act
        var exception = Record.Exception(() => QuestionCatalogLoader.Load(_directory.FullName));

        // Assert
        Assert.Contains("main.json", Assert.IsType<FileNotFoundException>(exception).Message);
    }

    [Fact]
    public void Load_HiddenFiles_SkipsThem()
    {
        // Arrange
        WriteCatalog();
        Write("main/a.json", Options);
        Write("main/.soy.json", Options);
        Write("main/.a.json.swp", "not json");
        Write(".DS_Store", "not json");

        // Act
        var catalog = QuestionCatalogLoader.Load(_directory.FullName);

        // Assert
        Assert.Equal(["x"], Assert.Single(catalog.Questions).Options.Select(o => o.Id));
    }

    [Theory]
    [InlineData("\"id\": \"x\"", "\"id\": \" \"", "id ' ', label 'X'")]
    [InlineData("\"label\": \"X\"", "\"label\": \"\"", "id 'x', label ''")]
    public void Load_OptionWithBlankIdOrLabel_ThrowsNamingTheFileAndOption(string original, string replacement, string option)
    {
        // Arrange
        WriteCatalog();
        Write("main/a.json", Options.Replace("\"x\"", "\"first\""));
        Write("main/b.json", Options.Replace(original, replacement));

        // Act
        var error = LoadError();

        // Assert
        Assert.Contains(Path.Combine(_directory.FullName, "main/b.json"), error);
        Assert.Contains(option, error);
    }

    [Theory]
    [InlineData("extra.json")]
    [InlineData("mian/a.json")]
    [InlineData("main/nested/a.json")]
    [InlineData("main/grains.jsn")]
    public void Load_FileOfNoDimension_ThrowsNamingTheFile(string name)
    {
        // Arrange
        WriteCatalog();
        Write("main/b.json", Options);
        Write(name, Options);

        // Act
        var error = LoadError();

        // Assert
        Assert.Contains(Path.Combine(_directory.FullName, name), error);
    }

    [Theory]
    [InlineData("\"label\": \"X\"", "\"lable\": \"X\"", "lable")]
    [InlineData("\"label\": \"X\", ", "", "label")]
    [InlineData("\"label\": \"X\"", "\"label\": null", "label")]
    [InlineData("\"label\": \"X\"", "\"label\": \"X\", \"label\": \"Y\"", "label")]
    [InlineData("\"label\": \"X\", ", "\"label\": \"X\" ", "main.json")]
    [InlineData("[{", "[null, {", "null entry")]
    public void Load_BrokenOptionsFile_ThrowsNamingTheFile(string original, string replacement, string detail)
    {
        // Arrange
        WriteCatalog();
        Write("main.json", Options.Replace(original, replacement));

        // Act
        var error = LoadError();

        // Assert
        Assert.Contains("main.json", error);
        Assert.Contains(detail, error);
    }

    [Theory]
    [InlineData("dimensions.json", """[{ "id": "main", "queryPosition": 1, "dropOrder": 1, "baseTerms": ["vegan"] }]""")]
    [InlineData("dimensions.json", "[]")]
    [InlineData("dimensions.json", """[{ "id": " ", "queryPosition": 1, "dropOrder": 1 }]""")]
    [InlineData("traits.json", """[{ "id": "warm", "txet": "Warm?", "trait": "warm" }]""")]
    [InlineData("traits.json", "")]
    public void Load_BrokenSharedFile_ThrowsNamingTheFile(string name, string json)
    {
        // Arrange
        WriteCatalog();
        Write("main.json", Options);
        Write(name, json);

        // Act
        var error = LoadError();

        // Assert
        Assert.Contains(name, error);
    }

    [Fact]
    public void Load_BrokenJson_KeepsTheJsonExceptionAsCause()
    {
        // Arrange
        WriteCatalog();
        Write("main.json", "[");

        // Act
        var exception = Record.Exception(() => QuestionCatalogLoader.Load(_directory.FullName));

        // Assert
        Assert.IsType<JsonException>(Assert.IsType<InvalidDataException>(exception).InnerException);
    }

    [Fact]
    public void Load_SameIdInTwoFiles_ThrowsNamingTheId()
    {
        // Arrange
        WriteCatalog();
        Write("main/a.json", Options);
        Write("main/b.json", Options);

        // Act
        var error = LoadError();

        // Assert
        Assert.Contains("Duplicate option id in question 'main': 'x'", error);
    }

    [Fact]
    public void Load_SharedQueryPosition_ThrowsNamingTheDimensions()
    {
        // Arrange
        WriteCatalog("""
            [{ "id": "main", "queryPosition": 1, "dropOrder": 1 }, { "id": "side", "queryPosition": 1, "dropOrder": 2 }]
            """);
        Write("main.json", Options);
        Write("side.json", Options);

        // Act
        var error = LoadError();

        // Assert
        Assert.Contains("'main', 'side'", error);
    }
}

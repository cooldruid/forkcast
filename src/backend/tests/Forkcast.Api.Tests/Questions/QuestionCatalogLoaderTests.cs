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

    private const string Group = $$"""
        { "label": "G", "options": {{Options}} }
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
        Write("avoid.json", "{}");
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
        var question = Assert.Single(catalog.Questions);
        Assert.Equal(["x"], Assert.Single(question.Options).Terms);
        Assert.Empty(question.Groups);
    }

    [Fact]
    public void Load_AvoidFile_ReturnsCoveredWordsByTypedWord()
    {
        // Arrange
        WriteCatalog();
        Write("main.json", Options);
        Write("avoid.json", """{ "fish": ["salmon", "tuna"] }""");

        // Act
        var catalog = QuestionCatalogLoader.Load(_directory.FullName);

        // Assert
        var kind = Assert.Single(catalog.AlsoAvoided);
        Assert.Equal("fish", kind.Key);
        Assert.Equal(["salmon", "tuna"], kind.Value);
    }

    [Fact]
    public void Load_DimensionFolder_ReturnsGroupsNamedAfterItsFiles()
    {
        // Arrange
        WriteCatalog();
        Write("main/legumes.json", """
            { "label": "Legumes", "text": "Any legumes?", "options": [{ "id": "x", "label": "X", "terms": ["x"] }] }
            """);
        Write("main/soy.json", Group.Replace("\"x\"", "\"y\""));

        // Act
        var catalog = QuestionCatalogLoader.Load(_directory.FullName);

        // Assert
        var groups = Assert.Single(catalog.Questions).Groups;
        Assert.Equal(["legumes", "soy"], groups.Select(g => g.Id));
        Assert.Equal(["Legumes", "G"], groups.Select(g => g.Label));
        Assert.Equal(["Any legumes?", null], groups.Select(g => g.Text));
        Assert.Equal(["x", "y"], groups.SelectMany(g => g.Options).Select(o => o.Id));
    }

    [Theory]
    [InlineData("\"label\": \"G\", ", "", "label", "a.json")]
    [InlineData("\"label\": \"G\"", "\"label\": null", "label", "a.json")]
    [InlineData("\"label\": \"G\"", "\"label\": \" \"", "blank label", "main/a")]
    public void Load_GroupWithoutLabel_ThrowsNamingTheGroup(
        string original, string replacement, string detail, string name)
    {
        // Arrange
        WriteCatalog();
        Write("main/a.json", Group.Replace(original, replacement));

        // Act
        var error = LoadError();

        // Assert
        Assert.Contains(detail, error);
        Assert.Contains(name, error);
    }

    [Fact]
    public void Load_DimensionFolder_ReturnsOptionsInFileNameOrder()
    {
        // Arrange
        WriteCatalog();
        Write("main/c.json", Group.Replace("\"x\"", "\"third\""));
        Write("main/a.json", Group.Replace("\"x\"", "\"first\""));
        Write("main/b.json", Group.Replace("\"x\"", "\"second\""));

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
            [{ "id": "x", "label": "X", "text": "Ex?", "terms": ["x"], "prior": 0.5, "maxMinutes": 20, "traits": { "warm": 0.9 }, "goesWith": ["g"] }]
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
        Assert.Equal(["g"], option.GoesWith);
        Assert.Equal("warm", Assert.Single(catalog.TraitQuestions).Trait);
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
    public void Load_UnexpectedFilesAndFolders_IgnoresThem()
    {
        // Arrange
        WriteCatalog();
        Write("main/a.json", Group);
        Write("main.json", "not json");
        Write("extra.json", "not json");
        Write("mian/a.json", "not json");
        Write("main/nested/a.json", "not json");
        Write("main/grains.jsn", "not json");
        Write("main/.soy.json", "not json");

        // Act
        var catalog = QuestionCatalogLoader.Load(_directory.FullName);

        // Assert
        Assert.Equal(["x"], Assert.Single(catalog.Questions).Options.Select(o => o.Id));
    }

    [Fact]
    public void Load_UnknownFieldsAndTraits_IgnoresThem()
    {
        // Arrange
        WriteCatalog("""[{ "id": "main", "queryPosition": 1, "dropOrder": 1, "anyPiror": 2 }]""");
        Write("main.json", """[{ "id": "x", "label": "X", "terms": ["x"], "priro": 2, "traits": { "craemy": 0.5 } }]""");

        // Act
        var catalog = QuestionCatalogLoader.Load(_directory.FullName);

        // Assert
        var question = Assert.Single(catalog.Questions);
        Assert.Null(question.AnyPrior);
        Assert.Equal(1, Assert.Single(question.Options).Prior);
    }

    [Theory]
    [InlineData("\"label\": \"X\", ", "", "label")]
    [InlineData("\"label\": \"X\"", "\"label\": null", "label")]
    [InlineData("\"label\": \"X\", ", "\"label\": \"X\" ", "main.json")]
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
    [InlineData("dimensions.json", """[{ "id": "main", "dropOrder": 1 }]""")]
    [InlineData("traits.json", """[{ "id": "warm", "trait": "warm" }]""")]
    [InlineData("traits.json", "null")]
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
        Write("main/a.json", Group);
        Write("main/b.json", Group);

        // Act
        var error = LoadError();

        // Assert
        Assert.Contains("Duplicate option id in question 'main': 'x'", error);
    }

    [Fact]
    public void Load_SharedQueryPosition_ThrowsNamingThePosition()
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
        Assert.Contains("Duplicate queryPosition: '1'", error);
    }
}

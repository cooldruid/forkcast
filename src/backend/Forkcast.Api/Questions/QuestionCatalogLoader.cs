using System.Text.Json;
using Forkcast.Domain.Questions;

namespace Forkcast.Api.Questions;

public static class QuestionCatalogLoader
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        RespectNullableAnnotations = true,
        AllowTrailingCommas = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
    };

    public static QuestionCatalog Load(string directory)
    {
        var catalog = new QuestionCatalog
        {
            Questions = [.. ReadList<CatalogDimension>(Path.Combine(directory, "dimensions.json"))
                .Select(d => ToQuestion(directory, d))],
            TraitQuestions = ReadList<TraitQuestion>(Path.Combine(directory, "traits.json")),
            AlsoAvoided = Read<Dictionary<string, IReadOnlyList<string>>>(Path.Combine(directory, "avoid.json")),
        };

        var errors = catalog.GetErrors();
        return errors.Count == 0
            ? catalog
            : throw new InvalidDataException($"Invalid catalog in '{directory}': {string.Join(' ', errors)}");
    }

    private static Question ToQuestion(string directory, CatalogDimension dimension)
    {
        var folder = Path.Combine(directory, dimension.Id);
        var isGrouped = Directory.Exists(folder);
        List<OptionGroup> groups = isGrouped ? ReadGroups(folder) : [];

        return new Question
        {
            Id = dimension.Id,
            QueryPosition = dimension.QueryPosition,
            DropOrder = dimension.DropOrder,
            AnyPrior = dimension.AnyPrior,
            AlwaysAsk = dimension.AlwaysAsk,
            MatchIngredients = dimension.MatchIngredients,
            Groups = groups,
            Options = isGrouped
                ? [.. groups.SelectMany(g => g.Options)]
                : ReadList<AnswerOption>(Path.Combine(directory, $"{dimension.Id}.json")),
        };
    }

    private static List<OptionGroup> ReadGroups(string folder) =>
        [.. Directory.EnumerateFiles(folder, "*.json", new EnumerationOptions())
            .Order(StringComparer.Ordinal)
            .Select(ReadGroup)];

    private static OptionGroup ReadGroup(string path)
    {
        var group = Read<CatalogGroup>(path);

        return new OptionGroup
        {
            Id = Path.GetFileNameWithoutExtension(path),
            Label = group.Label,
            Text = group.Text,
            Options = group.Options,
        };
    }

    private static List<T> ReadList<T>(string path) => Read<List<T>>(path);

    private static T Read<T>(string path)
        where T : class
    {
        using var stream = File.OpenRead(path);

        try
        {
            return JsonSerializer.Deserialize<T>(stream, JsonOptions)
                ?? throw new InvalidDataException($"Invalid catalog file '{path}': it is null.");
        }
        catch (JsonException exception)
        {
            throw new InvalidDataException($"Invalid catalog file '{path}': {exception.Message}", exception);
        }
    }
}

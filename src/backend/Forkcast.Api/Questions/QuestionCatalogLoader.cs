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
        };

        var errors = catalog.GetErrors();
        return errors.Count == 0
            ? catalog
            : throw new InvalidDataException($"Invalid catalog in '{directory}': {string.Join(' ', errors)}");
    }

    private static Question ToQuestion(string directory, CatalogDimension dimension) => new()
    {
        Id = dimension.Id,
        QueryPosition = dimension.QueryPosition,
        DropOrder = dimension.DropOrder,
        AnyPrior = dimension.AnyPrior,
        AlwaysAsk = dimension.AlwaysAsk,
        MatchIngredients = dimension.MatchIngredients,
        Options = [.. GetOptionFiles(directory, dimension.Id).SelectMany(ReadList<AnswerOption>)],
    };

    private static IEnumerable<string> GetOptionFiles(string directory, string dimensionId)
    {
        var folder = Path.Combine(directory, dimensionId);

        return Directory.Exists(folder)
            ? Directory.EnumerateFiles(folder, "*.json", new EnumerationOptions()).Order(StringComparer.Ordinal)
            : [Path.Combine(directory, $"{dimensionId}.json")];
    }

    private static List<T> ReadList<T>(string path)
    {
        using var stream = File.OpenRead(path);

        try
        {
            return JsonSerializer.Deserialize<List<T>>(stream, JsonOptions)
                ?? throw new InvalidDataException($"Invalid catalog file '{path}': it is null.");
        }
        catch (JsonException exception)
        {
            throw new InvalidDataException($"Invalid catalog file '{path}': {exception.Message}", exception);
        }
    }
}

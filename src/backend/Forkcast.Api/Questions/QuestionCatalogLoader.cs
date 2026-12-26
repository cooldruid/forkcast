using System.Text.Json;
using System.Text.Json.Serialization;
using Forkcast.Domain.Questions;

namespace Forkcast.Api.Questions;

public static class QuestionCatalogLoader
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        RespectNullableAnnotations = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        AllowDuplicateProperties = false,
        AllowTrailingCommas = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
    };

    public static QuestionCatalog Load(string directory)
    {
        directory = Path.TrimEndingDirectorySeparator(Path.GetFullPath(directory));
        var dimensionsFile = Path.Combine(directory, "dimensions.json");
        var traitsFile = Path.Combine(directory, "traits.json");

        var dimensions = ReadList<CatalogDimension>(dimensionsFile);
        if (dimensions.Count == 0 || dimensions.Any(d => string.IsNullOrWhiteSpace(d.Id)))
        {
            throw new InvalidDataException(
                $"Invalid catalog file '{dimensionsFile}': it needs at least one dimension and no blank ids.");
        }

        var sources = dimensions
            .Select(d => (Dimension: d, Files: GetOptionFiles(directory, d.Id).ToList()))
            .ToList();

        ThrowIfUnknownFiles(
            directory,
            [Path.Combine(directory, "README.md"), dimensionsFile, traitsFile, .. sources.SelectMany(s => s.Files)]);

        var catalog = new QuestionCatalog
        {
            Questions = [.. sources.Select(s => ToQuestion(s.Dimension, s.Files))],
            TraitQuestions = ReadList<TraitQuestion>(traitsFile),
        };

        var errors = catalog.GetErrors();
        return errors.Count == 0
            ? catalog
            : throw new InvalidDataException($"Invalid catalog in '{directory}': {string.Join(' ', errors)}");
    }

    private static IEnumerable<string> GetOptionFiles(string directory, string dimensionId)
    {
        var file = Path.Combine(directory, $"{dimensionId}.json");
        var folder = Path.Combine(directory, dimensionId);

        if (File.Exists(file) && Directory.Exists(folder))
        {
            throw new InvalidDataException(
                $"Invalid catalog: dimension '{dimensionId}' has both the file '{file}' and the folder '{folder}'.");
        }

        return Directory.Exists(folder)
            ? Directory.EnumerateFiles(folder, "*.json").Where(f => !IsHidden(f)).Order(StringComparer.Ordinal)
            : [file];
    }

    private static bool IsHidden(string file) => Path.GetFileName(file).StartsWith('.');

    private static void ThrowIfUnknownFiles(string directory, HashSet<string> knownFiles)
    {
        var unknownFiles = Directory.EnumerateFiles(directory, "*", SearchOption.AllDirectories)
            .Where(f => !IsHidden(f) && !knownFiles.Contains(f))
            .Order(StringComparer.Ordinal)
            .ToList();

        if (unknownFiles.Count > 0)
        {
            throw new InvalidDataException(
                $"Invalid catalog: no dimension uses '{string.Join("', '", unknownFiles)}'.");
        }
    }

    private static Question ToQuestion(CatalogDimension dimension, IEnumerable<string> optionFiles) => new()
    {
        Id = dimension.Id,
        QueryPosition = dimension.QueryPosition,
        DropOrder = dimension.DropOrder,
        AnyPrior = dimension.AnyPrior,
        AlwaysAsk = dimension.AlwaysAsk,
        MatchIngredients = dimension.MatchIngredients,
        Options = [.. optionFiles.SelectMany(ReadOptions)],
    };

    private static List<AnswerOption> ReadOptions(string path)
    {
        var options = ReadList<AnswerOption>(path);

        var blank = options.FindIndex(o => string.IsNullOrWhiteSpace(o.Id) || string.IsNullOrWhiteSpace(o.Label));
        return blank < 0
            ? options
            : throw new InvalidDataException(
                $"Invalid catalog file '{path}': option {blank + 1} (id '{options[blank].Id}', "
                + $"label '{options[blank].Label}') has a blank id or label.");
    }

    private static List<T> ReadList<T>(string path)
        where T : class
    {
        using var stream = File.OpenRead(path);

        List<T?>? items;
        try
        {
            items = JsonSerializer.Deserialize<List<T?>>(stream, JsonOptions);
        }
        catch (JsonException exception)
        {
            throw new InvalidDataException($"Invalid catalog file '{path}': {exception.Message}", exception);
        }

        return items is not null && items.All(i => i is not null)
            ? [.. items.OfType<T>()]
            : throw new InvalidDataException($"Invalid catalog file '{path}': it is null or has a null entry.");
    }
}

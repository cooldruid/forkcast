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
        AllowTrailingCommas = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
    };

    public static QuestionCatalog Load(string path)
    {
        using var stream = File.OpenRead(path);
        return Parse(stream);
    }

    public static QuestionCatalog Parse(Stream json)
    {
        var catalog = JsonSerializer.Deserialize<QuestionCatalog>(json, JsonOptions)
            ?? throw new InvalidDataException("The question config is empty.");

        var errors = catalog.GetErrors();
        return errors.Count == 0
            ? catalog
            : throw new InvalidDataException($"Invalid question config: {string.Join(' ', errors)}");
    }
}

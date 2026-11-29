using System.Net;
using System.Text.Json;
using System.Xml;
using AngleSharp.Html.Parser;
using Forkcast.Domain;

namespace Forkcast.Integration.Web;

public sealed class JsonLdRecipeExtractor
{
    private const int MaxDepth = 16;

    private static readonly JsonDocumentOptions JsonOptions = new()
    {
        AllowTrailingCommas = true,
        CommentHandling = JsonCommentHandling.Skip,
        MaxDepth = 64,
    };

    private readonly HtmlParser _htmlParser = new();

    public Candidate? Extract(string html, Uri pageUrl)
    {
        ArgumentNullException.ThrowIfNull(pageUrl);
        if (string.IsNullOrWhiteSpace(html))
        {
            return null;
        }

        using var document = _htmlParser.ParseDocument(html);

        foreach (var script in document.QuerySelectorAll("script[type]"))
        {
            if (!IsJsonLdType(script.GetAttribute("type")))
            {
                continue;
            }

            var candidate = TryExtractFromBlock(script.TextContent, pageUrl);
            if (candidate is not null)
            {
                return candidate;
            }
        }

        return null;
    }

    private static bool IsJsonLdType(string? type) =>
        type is not null
        && type.Split(';', 2)[0].Trim().Equals("application/ld+json", StringComparison.OrdinalIgnoreCase);

    private static Candidate? TryExtractFromBlock(string json, Uri pageUrl)
    {
        json = StripCData(json.Trim());
        if (json.Length == 0)
        {
            return null;
        }

        JsonDocument parsed;
        try
        {
            parsed = JsonDocument.Parse(json, JsonOptions);
        }
        catch (JsonException)
        {
            return null;
        }

        using (parsed)
        {
            var nodesById = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
            IndexNodes(parsed.RootElement, nodesById, 0);

            return FindRecipe(parsed.RootElement, 0) is { } recipe
                ? Map(recipe, pageUrl, nodesById)
                : null;
        }
    }

    private static string StripCData(string json)
    {
        const string open = "<![CDATA[";
        const string close = "]]>";
        var start = json.IndexOf(open, StringComparison.Ordinal);
        var end = json.LastIndexOf(close, StringComparison.Ordinal);
        return start >= 0 && end > start
            ? json[(start + open.Length)..end].Trim().TrimEnd('/').Trim()
            : json;
    }

    private static JsonElement? FindRecipe(JsonElement element, int depth)
    {
        if (depth > MaxDepth)
        {
            return null;
        }

        switch (element.ValueKind)
        {
            case JsonValueKind.Array:
                foreach (var item in element.EnumerateArray())
                {
                    if (FindRecipe(item, depth + 1) is { } found)
                    {
                        return found;
                    }
                }

                return null;

            case JsonValueKind.Object:
                if (IsRecipe(element))
                {
                    return element;
                }

                foreach (var container in (ReadOnlySpan<string>)["@graph", "mainEntity"])
                {
                    if (element.TryGetProperty(container, out var inner)
                        && FindRecipe(inner, depth + 1) is { } found)
                    {
                        return found;
                    }
                }

                return null;

            default:
                return null;
        }
    }

    private static bool IsRecipe(JsonElement node)
    {
        if (!node.TryGetProperty("@type", out var type))
        {
            return false;
        }

        return type.ValueKind switch
        {
            JsonValueKind.String => IsRecipeTypeName(type.GetString()),
            JsonValueKind.Array => type.EnumerateArray()
                .Any(t => t.ValueKind == JsonValueKind.String && IsRecipeTypeName(t.GetString())),
            _ => false,
        };
    }

    private static bool IsRecipeTypeName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return false;
        }

        var local = name.Trim();
        var cut = local.LastIndexOfAny(['/', ':', '#']);
        if (cut >= 0)
        {
            local = local[(cut + 1)..];
        }

        return local.Equals("Recipe", StringComparison.OrdinalIgnoreCase);
    }

    private static void IndexNodes(JsonElement element, Dictionary<string, JsonElement> index, int depth)
    {
        if (depth > MaxDepth)
        {
            return;
        }

        switch (element.ValueKind)
        {
            case JsonValueKind.Array:
                foreach (var item in element.EnumerateArray())
                {
                    IndexNodes(item, index, depth + 1);
                }

                break;

            case JsonValueKind.Object:
                if (element.TryGetProperty("@id", out var id)
                    && id.ValueKind == JsonValueKind.String
                    && element.EnumerateObject().Count() > 1)
                {
                    index.TryAdd(id.GetString()!, element);
                }

                if (element.TryGetProperty("@graph", out var graph))
                {
                    IndexNodes(graph, index, depth + 1);
                }

                break;
        }
    }

    private static Candidate? Map(JsonElement recipe, Uri pageUrl, Dictionary<string, JsonElement> nodesById)
    {
        var title = GetText(recipe, "name");
        if (title is null)
        {
            return null;
        }

        return new Candidate
        {
            Title = title,
            Url = pageUrl,
            Source = RecipeSourceKind.Web,
            ImageUrl = GetImageUrl(recipe, pageUrl, nodesById),
            TotalTime = GetTotalTime(recipe),
            Ingredients = GetStrings(recipe, "recipeIngredient", ListSplit.Lines)
                ?? GetStrings(recipe, "ingredients", ListSplit.Lines),
            Cuisine = GetStrings(recipe, "recipeCuisine", ListSplit.Commas),
            Category = GetStrings(recipe, "recipeCategory", ListSplit.Commas),
            Keywords = GetStrings(recipe, "keywords", ListSplit.Commas),
        };
    }

    private static TimeSpan? GetTotalTime(JsonElement recipe)
    {
        if (GetDuration(recipe, "totalTime") is { } total)
        {
            return total;
        }

        var prep = GetDuration(recipe, "prepTime");
        var cook = GetDuration(recipe, "cookTime");
        return prep is null && cook is null
            ? null
            : (prep ?? TimeSpan.Zero) + (cook ?? TimeSpan.Zero);
    }

    private static TimeSpan? GetDuration(JsonElement node, string property)
    {
        if (GetText(node, property) is not { } raw)
        {
            return null;
        }

        try
        {
            var value = XmlConvert.ToTimeSpan(raw);
            return value > TimeSpan.Zero ? value : null;
        }
        catch (Exception e) when (e is FormatException or OverflowException)
        {
            return null;
        }
    }

    private static Uri? GetImageUrl(JsonElement recipe, Uri pageUrl, Dictionary<string, JsonElement> nodesById) =>
        recipe.TryGetProperty("image", out var image) ? FindImageUrl(image, pageUrl, nodesById, 0) : null;

    private static Uri? FindImageUrl(
        JsonElement element, Uri pageUrl, Dictionary<string, JsonElement> nodesById, int depth)
    {
        if (depth > 4)
        {
            return null;
        }

        switch (element.ValueKind)
        {
            case JsonValueKind.String:
                return ToHttpUri(element.GetString(), pageUrl);

            case JsonValueKind.Array:
                foreach (var item in element.EnumerateArray())
                {
                    if (FindImageUrl(item, pageUrl, nodesById, depth + 1) is { } uri)
                    {
                        return uri;
                    }
                }

                return null;

            case JsonValueKind.Object:
                foreach (var property in (ReadOnlySpan<string>)["url", "contentUrl"])
                {
                    if (element.TryGetProperty(property, out var value)
                        && FindImageUrl(value, pageUrl, nodesById, depth + 1) is { } uri)
                    {
                        return uri;
                    }
                }

                if (element.TryGetProperty("@id", out var id)
                    && id.ValueKind == JsonValueKind.String
                    && nodesById.TryGetValue(id.GetString()!, out var target))
                {
                    return FindImageUrl(target, pageUrl, nodesById, depth + 1);
                }

                return null;

            default:
                return null;
        }
    }

    private static Uri? ToHttpUri(string? value, Uri pageUrl)
    {
        if (string.IsNullOrWhiteSpace(value)
            || !Uri.TryCreate(pageUrl, WebUtility.HtmlDecode(value.Trim()), out var uri))
        {
            return null;
        }

        return uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps ? uri : null;
    }

    private enum ListSplit
    {
        Commas,
        Lines,
    }

    private static string? GetText(JsonElement node, string property)
    {
        if (!node.TryGetProperty(property, out var value))
        {
            return null;
        }

        var raw = value.ValueKind switch
        {
            JsonValueKind.String => value.GetString(),
            JsonValueKind.Array => value.EnumerateArray()
                .Where(v => v.ValueKind == JsonValueKind.String)
                .Select(v => v.GetString())
                .FirstOrDefault(s => !string.IsNullOrWhiteSpace(s)),
            _ => null,
        };

        return Clean(raw);
    }

    private static IReadOnlyList<string>? GetStrings(JsonElement node, string property, ListSplit split)
    {
        if (!node.TryGetProperty(property, out var value))
        {
            return null;
        }

        IEnumerable<string?> raw = value.ValueKind switch
        {
            JsonValueKind.String => SplitList(value.GetString(), split),
            JsonValueKind.Array => value.EnumerateArray()
                .Where(v => v.ValueKind == JsonValueKind.String)
                .Select(v => v.GetString()),
            _ => [],
        };

        var list = raw.Select(Clean).OfType<string>().Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        return list.Count > 0 ? list : null;
    }

    private static IEnumerable<string?> SplitList(string? value, ListSplit split) =>
        value is null
            ? []
            : value.Split(split == ListSplit.Commas ? [','] : ['\n', '\r']);

    private static string? Clean(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var decoded = WebUtility.HtmlDecode(value);
        var collapsed = string.Join(' ', decoded.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        return collapsed.Length > 0 ? collapsed : null;
    }
}

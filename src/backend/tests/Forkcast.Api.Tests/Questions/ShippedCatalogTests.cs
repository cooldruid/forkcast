using System.Text.Json;
using System.Text.Json.Nodes;
using Forkcast.Api.Questions;
using Forkcast.Domain.Questions;

namespace Forkcast.Api.Tests.Questions;

public class ShippedCatalogTests
{
    private const string Expected = """
        {
          "questions": [
            { "id": "format", "queryPosition": 4, "dropOrder": 3, "anyPrior": 1, "options": [
              { "id": "soup", "label": "Soup", "text": "A bowl of soup?", "terms": ["soup", "chowder", "bisque", "ramen", "minestrone", "gazpacho", "laksa"], "traits": { "warm": 0.95, "light": 0.7, "handheld": 0, "fresh": 0.1, "creamy": 0.5, "comfort": 0.8 } },
              { "id": "pasta", "label": "Pasta", "text": "Pasta?", "terms": ["pasta", "spaghetti", "penne", "lasagna", "linguine", "fettuccine", "macaroni", "gnocchi"], "traits": { "warm": 0.85, "light": 0.2, "handheld": 0, "fresh": 0.2, "creamy": 0.6, "comfort": 0.9 } },
              { "id": "rice", "label": "Rice dish", "text": "Something with rice?", "terms": ["rice", "risotto", "paella", "biryani", "pilaf"], "traits": { "warm": 0.85, "light": 0.4, "handheld": 0, "fresh": 0.2, "comfort": 0.6 } },
              { "id": "salad", "label": "Salad", "text": "A salad?", "terms": ["salad"], "traits": { "warm": 0.1, "light": 0.9, "handheld": 0.1, "fresh": 1, "creamy": 0.2, "comfort": 0.1 } },
              { "id": "stew", "label": "Stew", "text": "A hearty stew?", "terms": ["stew", "goulash"], "traits": { "warm": 1, "light": 0.2, "handheld": 0, "fresh": 0.05, "creamy": 0.4, "comfort": 0.95 } },
              { "id": "bake", "label": "Bake", "text": "Something baked in the oven?", "terms": ["bake", "casserole", "gratin"], "traits": { "warm": 0.95, "light": 0.15, "handheld": 0.1, "fresh": 0.05, "creamy": 0.7, "comfort": 0.9 } },
              { "id": "sandwich", "label": "Sandwich / wrap", "text": "A sandwich or wrap?", "terms": ["sandwich", "wrap"], "traits": { "warm": 0.4, "light": 0.5, "handheld": 1, "fresh": 0.6, "creamy": 0.3, "comfort": 0.5 } },
              { "id": "burger", "label": "Burger", "text": "A burger?", "terms": ["burger"], "traits": { "warm": 0.8, "light": 0.1, "handheld": 1, "fresh": 0.3, "creamy": 0.2, "comfort": 0.85 } },
              { "id": "stirfry", "label": "Stir fry", "text": "A stir fry?", "terms": ["stir fry"], "traits": { "warm": 0.9, "light": 0.6, "handheld": 0, "fresh": 0.6, "creamy": 0.1, "comfort": 0.4, "spicy": 0.6 } }
            ] },
            { "id": "cuisine", "queryPosition": 3, "dropOrder": 2, "anyPrior": 1, "options": [
              { "id": "italian", "label": "Italian", "text": "Italian?", "terms": ["italian"], "traits": { "spicy": 0.15, "handheld": 0.2, "fresh": 0.5 } },
              { "id": "mexican", "label": "Mexican", "text": "Mexican?", "terms": ["mexican"], "traits": { "spicy": 0.75, "handheld": 0.8, "fresh": 0.6 } },
              { "id": "indian", "label": "Indian", "text": "Indian?", "terms": ["indian"], "traits": { "spicy": 0.85, "handheld": 0.1, "fresh": 0.2 } },
              { "id": "thai", "label": "Thai", "text": "Thai?", "terms": ["thai"], "traits": { "spicy": 0.85, "fresh": 0.7 } },
              { "id": "japanese", "label": "Japanese", "text": "Japanese?", "terms": ["japanese"], "traits": { "spicy": 0.2, "handheld": 0.4, "fresh": 0.7 } },
              { "id": "chinese", "label": "Chinese", "text": "Chinese?", "terms": ["chinese"], "traits": { "spicy": 0.6, "fresh": 0.4 } },
              { "id": "middleeastern", "label": "Middle Eastern", "text": "Middle Eastern?", "terms": ["middle eastern"], "traits": { "spicy": 0.4, "handheld": 0.7, "fresh": 0.8 } },
              { "id": "mediterranean", "label": "Mediterranean", "text": "Mediterranean?", "terms": ["mediterranean"], "traits": { "spicy": 0.1, "fresh": 0.9 } }
            ] },
            { "id": "main", "queryPosition": 2, "dropOrder": 4, "anyPrior": 1, "matchIngredients": true, "options": [
              { "id": "chickpeas", "label": "Chickpeas", "text": "Chickpeas?", "terms": ["chickpeas"], "traits": { "creamy": 0.5, "comfort": 0.6 } },
              { "id": "lentils", "label": "Lentils", "text": "Lentils?", "terms": ["lentils"], "traits": { "creamy": 0.5, "comfort": 0.8 } },
              { "id": "beans", "label": "Beans", "text": "Beans?", "terms": ["beans"], "traits": { "comfort": 0.8 } },
              { "id": "tofu", "label": "Tofu", "text": "Tofu?", "terms": ["tofu"], "traits": { "creamy": 0.2, "comfort": 0.3 } },
              { "id": "mushrooms", "label": "Mushrooms", "text": "Mushrooms?", "terms": ["mushrooms"], "traits": { "creamy": 0.7, "comfort": 0.7 } },
              { "id": "potatoes", "label": "Potatoes", "text": "Potatoes?", "terms": ["potatoes"], "traits": { "creamy": 0.6, "comfort": 1 } },
              { "id": "cauliflower", "label": "Cauliflower", "text": "Cauliflower?", "terms": ["cauliflower"], "traits": { "creamy": 0.5 } },
              { "id": "eggplant", "label": "Eggplant", "text": "Eggplant?", "terms": ["eggplant"], "traits": { "comfort": 0.6 } }
            ] },
            { "id": "time", "queryPosition": 1, "dropOrder": 1, "anyPrior": 4, "alwaysAsk": true, "options": [
              { "id": "quick", "label": "Quick", "text": "In a hurry?", "terms": ["quick", "30 minute"], "maxMinutes": 30 }
            ] }
          ],
          "traitQuestions": [
            { "id": "warm", "text": "Something warm?", "trait": "warm" },
            { "id": "light", "text": "Something light?", "trait": "light" },
            { "id": "spicy", "text": "In the mood for spicy?", "trait": "spicy" },
            { "id": "handheld", "text": "Something you can eat with your hands?", "trait": "handheld" },
            { "id": "fresh", "text": "Fresh and crunchy?", "trait": "fresh" },
            { "id": "creamy", "text": "Creamy?", "trait": "creamy" },
            { "id": "comfort", "text": "Comfort food?", "trait": "comfort" }
          ]
        }
        """;

    private static JsonNode? ToNode(QuestionCatalog catalog) =>
        JsonSerializer.SerializeToNode(catalog, JsonSerializerOptions.Web);

    [Fact]
    public void Load_ShippedCatalog_HasTheExpectedValues()
    {
        // Arrange
        var expected = ToNode(JsonSerializer.Deserialize<QuestionCatalog>(Expected, JsonSerializerOptions.Web)!);

        // Act
        var catalog = QuestionCatalogLoader.Load(Path.Combine(AppContext.BaseDirectory, "catalog"));

        // Assert
        var actual = ToNode(catalog);
        Assert.True(JsonNode.DeepEquals(expected, actual), $"The shipped catalog changed: {actual?.ToJsonString()}");
    }
}

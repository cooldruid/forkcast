using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Forkcast.Api.Tests;

public sealed class ApiFactory : WebApplicationFactory<Program>
{
    public const string UserName = "anna";
    public const string Password = "correct horse";

    private const string Dimensions = """
        [
          { "id": "format", "queryPosition": 4, "dropOrder": 3, "anyPrior": 1 },
          { "id": "cuisine", "queryPosition": 3, "dropOrder": 2, "anyPrior": 1 },
          { "id": "main", "queryPosition": 2, "dropOrder": 4, "anyPrior": 1, "matchIngredients": true },
          { "id": "time", "queryPosition": 1, "dropOrder": 1, "anyPrior": 4, "alwaysAsk": true }
        ]
        """;

    private const string Traits = """
        [{ "id": "warm", "text": "Something warm?", "trait": "warm" }]
        """;

    private const string Formats = """
        [
          { "id": "soup", "label": "Soup", "terms": ["soup"], "traits": { "warm": 0.9 } },
          { "id": "salad", "label": "Salad", "terms": ["salad"], "traits": { "warm": 0.1 } }
        ]
        """;

    private const string Cuisines = """
        [
          { "id": "italian", "label": "Italian", "terms": ["italian"] },
          { "id": "mexican", "label": "Mexican", "terms": ["mexican"] }
        ]
        """;

    private const string Mains = """
        [
          { "id": "lentils", "label": "Lentils", "terms": ["lentils"] },
          { "id": "tofu", "label": "Tofu", "terms": ["tofu"] },
          { "id": "chicken", "label": "Chicken", "terms": ["chicken"], "notFor": ["vegan"] }
        ]
        """;

    private const string Legumes = """
        {
          "label": "Legumes",
          "options": [
            { "id": "lentils", "label": "Lentils", "terms": ["lentils"] },
            { "id": "chickpeas", "label": "Chickpeas", "terms": ["chickpeas"] }
          ]
        }
        """;

    private const string Times = """
        [{ "id": "quick", "label": "Quick", "terms": ["quick"], "maxMinutes": 30 }]
        """;

    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("forkcast-api-tests-");
    private readonly Lazy<string> _sessionCookie;

    public ApiFactory()
    {
        _sessionCookie = new Lazy<string>(() => Task.Run(CreateAccountAsync).GetAwaiter().GetResult());
        Directory.CreateDirectory(CatalogPath);
        WriteCatalogFile("dimensions.json", Dimensions);
        WriteCatalogFile("traits.json", Traits);
        WriteCatalogFile("avoid.json", "{}");
        WriteCatalogFile("format.json", Formats);
        WriteCatalogFile("cuisine.json", Cuisines);
        WriteCatalogFile("main.json", Mains);
        WriteCatalogFile("time.json", Times);
    }

    public string SettingsPath => Path.Combine(_directory.FullName, "settings.json");

    public string AccountsPath => Path.Combine(_directory.FullName, "accounts.json");

    public string KeysPath => Path.Combine(_directory.FullName, "keys");

    public string SessionCookie => _sessionCookie.Value;

    private string CatalogPath => Path.Combine(_directory.FullName, "catalog");

    public HttpClient CreateLoggedInClient(WebApplicationFactory<Program>? application = null)
    {
        var cookie = SessionCookie;
        var client = (application ?? this).CreateClient();
        client.DefaultRequestHeaders.Add("Cookie", cookie);
        return client;
    }

    public WebApplicationFactory<Program> WithGroupedMains(Action<IWebHostBuilder> configure)
    {
        var path = Path.Combine(_directory.FullName, $"grouped-{Guid.NewGuid():N}");
        Directory.CreateDirectory(Path.Combine(path, "main"));
        foreach (var file in Directory.GetFiles(CatalogPath).Where(f => Path.GetFileName(f) != "main.json"))
        {
            File.Copy(file, Path.Combine(path, Path.GetFileName(file)));
        }

        File.WriteAllText(Path.Combine(path, "main", "legumes.json"), Legumes);

        return WithWebHostBuilder(host => configure(host.UseSetting("CatalogPath", path)));
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder) => builder
        .UseSetting("Settings:Path", SettingsPath)
        .UseSetting("Accounts:Path", AccountsPath)
        .UseSetting("CatalogPath", CatalogPath);

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (disposing && Directory.Exists(_directory.FullName))
        {
            _directory.Delete(recursive: true);
        }
    }

    private async Task<string> CreateAccountAsync()
    {
        using var client = CreateClient();
        var response = await client.PostAsJsonAsync("/api/setup", new { userName = UserName, password = Password });
        response.EnsureSuccessStatusCode();
        return response.Headers.GetValues("Set-Cookie").Single().Split(';')[0];
    }

    private void WriteCatalogFile(string name, string json) => File.WriteAllText(Path.Combine(CatalogPath, name), json);
}

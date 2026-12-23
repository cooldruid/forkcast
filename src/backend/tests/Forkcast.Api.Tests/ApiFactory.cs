using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Forkcast.Api.Tests;

public sealed class ApiFactory : WebApplicationFactory<Program>
{
    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("forkcast-api-tests-");

    public string SettingsPath => Path.Combine(_directory.FullName, "settings.json");

    protected override void ConfigureWebHost(IWebHostBuilder builder) =>
        builder.UseSetting("Settings:Path", SettingsPath);

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (disposing && Directory.Exists(_directory.FullName))
        {
            _directory.Delete(recursive: true);
        }
    }
}

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

// Serve the built frontend from wwwroot (populated in the Docker image).
app.UseDefaultFiles();
app.UseStaticFiles();

app.MapGet("/api/health", () => Results.Ok(new { status = "ok" }));

// SPA fallback: any non-file, non-API route gets index.html.
app.MapFallbackToFile("index.html");

app.Run();

using Forkcast.Api.Accounts;
using Forkcast.Api.Batches;
using Forkcast.Api.Debugging;
using Forkcast.Api.Errors;
using Forkcast.Api.Mealie;
using Forkcast.Api.Questions;
using Forkcast.Api.Quiz;
using Forkcast.Api.Settings;
using Forkcast.Application.Accounts;
using Forkcast.Application.Mealie;
using Forkcast.Application.Settings;
using Forkcast.Domain.Batches;
using Forkcast.Domain.Queries;
using Forkcast.Domain.Questions;
using Forkcast.Domain.Quiz;
using Forkcast.Domain.Selection;
using Forkcast.Infrastructure.Accounts;
using Forkcast.Infrastructure.Mealie;
using Forkcast.Infrastructure.Search;
using Forkcast.Infrastructure.Settings;

var builder = WebApplication.CreateBuilder(args);

var catalogPath = Path.Combine(AppContext.BaseDirectory, builder.Configuration["CatalogPath"] ?? "catalog");

builder.Services.AddSingleton(QuestionCatalogLoader.Load(catalogPath));
builder.Services.AddSingleton<QueryBuilder>();

var selectionOptions = builder.Configuration.GetSection("Selection").Get<SelectionOptions>() ?? new SelectionOptions();
ArgumentOutOfRangeException.ThrowIfNegativeOrZero(selectionOptions.BatchSize);
if (selectionOptions.GetErrors() is { Count: > 0 } selectionErrors)
{
    throw new InvalidDataException($"Invalid Selection settings: {string.Join(' ', selectionErrors)}");
}

builder.Services.AddSingleton(selectionOptions);

var quizOptions = builder.Configuration.GetSection("Quiz").Get<QuizOptions>() ?? new QuizOptions();
if (quizOptions.GetErrors() is { Count: > 0 } quizErrors)
{
    throw new InvalidDataException($"Invalid Quiz settings: {string.Join(' ', quizErrors)}");
}

builder.Services.AddSingleton(quizOptions);
builder.Services.AddSingleton<TasteCalculator>();
builder.Services.AddSingleton<QuizStatusCalculator>();
builder.Services.AddSingleton<QuestionPicker>();
builder.Services.AddSingleton<QueryPlanner>();
builder.Services.AddSingleton<CandidateValidator>();
builder.Services.AddSingleton<RecipeMatcher>();
builder.Services.AddSingleton<RelevanceScorer>();
builder.Services.AddSingleton<CandidateRanker>();
builder.Services.AddSingleton<CandidateDeduplicator>();
builder.Services.AddSingleton<CandidateSelector>();
builder.Services.AddTransient<BatchService>();
builder.Services.AddSingleton<SettingsService>();
builder.Services.AddTransient<MealieRecipeService>();
builder.Services.AddSingleton<AccountService>();
builder.Services.AddSingleton(new DebugMode(builder.Configuration.GetValue<bool>("DebugMode")));

builder.Services.AddRecipeSearch(builder.Configuration.GetSection("Search"));
builder.Services.AddMealieClient();
builder.Services.AddSettingsStorage(
    builder.Configuration.GetSection("Settings"), builder.Environment.ContentRootPath);
builder.Services.AddAccountStorage(
    builder.Configuration.GetSection("Accounts"), builder.Environment.ContentRootPath);
builder.Services.AddAccountAuthentication();

builder.Services.AddProblemDetails(options => options.CustomizeProblemDetails = context =>
{
    if (context.ProblemDetails.Status is >= 400 and < 500)
    {
        context.ProblemDetails.Detail ??= ApiExceptionHandler.InvalidRequestDetail;
    }
});
builder.Services.AddExceptionHandler<ApiExceptionHandler>();

var app = builder.Build();

app.UseExceptionHandler(new ExceptionHandlerOptions { SuppressDiagnosticsCallback = _ => false });
app.UseStatusCodePages();

app.UseDefaultFiles();
app.UseStaticFiles();

app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapGet("/api/health", () => Results.Ok(new { status = "ok" })).AllowAnonymous();
app.MapAccountEndpoints();
app.MapQuizEndpoints();
app.MapBatchEndpoints();
app.MapSettingsEndpoints();
app.MapMealieEndpoints();

app.MapFallbackToFile("index.html").AllowAnonymous();

app.Run();

using System.Diagnostics;
using Forkcast.Domain.Queries;
using Forkcast.Domain.Questions;
using Forkcast.Domain.Quiz;

namespace Forkcast.Domain.Tests.Quiz;

public class LargeCatalogTests
{
    private const int DimensionCount = 6;
    private const int OptionCount = 30;

    private static readonly QuizOptions Options = new() { QueriesPerBatch = 1000 };

    private static QuestionCatalog CreateCatalog() => new()
    {
        Questions =
        [
            .. Enumerable.Range(0, DimensionCount).Select(d => new Question
            {
                Id = $"d{d}",
                QueryPosition = d,
                DropOrder = d,
                AnyPrior = 1,
                Options = [.. Enumerable.Range(0, OptionCount).Select(i => TestQuiz.Option($"d{d}o{i}"))],
            }),
        ],
    };

    [Fact]
    public void Next_SixDimensionsOfThirtyOptions_BuildsAndPicksAQuestionQuickly()
    {
        // Arrange
        var catalog = CreateCatalog();
        var stopwatch = Stopwatch.StartNew();

        // Act
        var picker = new QuestionPicker(
            catalog,
            new TasteCalculator(catalog, Options),
            new QuizStatusCalculator(catalog, Options),
            Options);
        var step = picker.Next(new Evidence(), 1);
        stopwatch.Stop();

        // Assert
        Assert.NotNull(step.Question);
        Assert.True(stopwatch.Elapsed < TimeSpan.FromSeconds(5));
    }

    [Fact]
    public void Plan_SixDimensionsOfThirtyOptions_UsesAtMostShortlistSizeOptionsPerDimension()
    {
        // Arrange
        var catalog = CreateCatalog();
        var belief = new TasteCalculator(catalog, Options).Calculate(new Evidence());
        var planner = new QueryPlanner(catalog, new QueryBuilder(catalog), Options);
        var stopwatch = Stopwatch.StartNew();

        // Act
        var plan = planner.Plan(belief, new Evidence(), [], 1, 0);
        stopwatch.Stop();

        // Assert
        Assert.True(stopwatch.Elapsed < TimeSpan.FromSeconds(5));
        Assert.InRange(plan.Queries.Count, 1, (int)Math.Pow(Options.ShortlistSize, DimensionCount));
        foreach (var question in catalog.Questions)
        {
            var used = plan.Queries
                .SelectMany(q => q.Selections)
                .Where(s => s.Key == question.Id)
                .Select(s => s.Value.Id)
                .Distinct();
            Assert.True(used.Count() <= Options.ShortlistSize);
        }
    }
}

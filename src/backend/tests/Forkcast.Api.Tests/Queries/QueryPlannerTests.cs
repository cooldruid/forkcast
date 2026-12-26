using Forkcast.Api.Questions;
using Forkcast.Domain.Queries;
using Forkcast.Domain.Quiz;

namespace Forkcast.Api.Tests.Queries;

public class QueryPlannerTests
{
    private const int Seeds = 200;

    [Fact]
    public void Plan_TraitAnswersAgainstALikedFormat_StillPlansBothDishes()
    {
        // Arrange
        var catalog = QuestionCatalogLoader.Load(Path.Combine(AppContext.BaseDirectory, "catalog"));
        var options = new QuizOptions();
        var evidence = new Evidence
        {
            Answers =
            [
                new QuizAnswer("format:soup", AnswerValues.Yes),
                new QuizAnswer("format:sandwich", AnswerValues.Yes),
                new QuizAnswer("cuisine:mexican", AnswerValues.Yes),
                new QuizAnswer("main:beans", AnswerValues.Yes),
                new QuizAnswer("handheld", AnswerValues.No),
                new QuizAnswer("spicy", AnswerValues.No),
                new QuizAnswer("warm", AnswerValues.No),
            ],
        };
        var belief = new TasteCalculator(catalog, options).Calculate(evidence);
        var planner = new QueryPlanner(catalog, new QueryBuilder(catalog), options);

        // Act
        var plans = Enumerable.Range(0, Seeds).Select(seed => planner.Plan(belief, evidence, [], seed, 0)).ToList();

        // Assert
        Assert.All(plans, plan =>
        {
            var texts = plan.Queries.Select(q => q.Text).ToList();
            Assert.Contains("beans mexican soup recipe", texts);
            Assert.Contains("beans mexican sandwich recipe", texts);
        });
    }
}

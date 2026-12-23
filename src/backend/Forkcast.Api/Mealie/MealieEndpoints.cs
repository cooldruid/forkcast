using Forkcast.Application.Mealie;

namespace Forkcast.Api.Mealie;

public static class MealieEndpoints
{
    private const string InvalidUrlDetail = "This recipe's address isn't valid.";

    public static void MapMealieEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/mealie/recipes", AddRecipeAsync);
    }

    private static async Task<IResult> AddRecipeAsync(
        AddRecipeRequest request, MealieRecipeService service, CancellationToken cancellationToken)
    {
        if (!request.TryGetRecipeUrl(out var recipeUrl))
        {
            return Results.ValidationProblem(
                new Dictionary<string, string[]> { ["url"] = [InvalidUrlDetail] }, detail: InvalidUrlDetail);
        }

        var added = await service.AddAsync(recipeUrl, cancellationToken);
        return Results.Ok(new AddRecipeResponse(AlreadyInMealie: !added));
    }
}

using Forkcast.Application.Settings;
using Forkcast.Domain;
using Microsoft.AspNetCore.Diagnostics;

namespace Forkcast.Api.Errors;

public sealed class ApiExceptionHandler(IProblemDetailsService problemDetails) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        var (status, detail) = exception switch
        {
            RecipeSearchException => (
                StatusCodes.Status503ServiceUnavailable,
                "Recipe search is unavailable right now. Please try again in a few minutes."),
            ContradictoryAnswersException => (
                StatusCodes.Status422UnprocessableEntity,
                "Those answers rule out every option. Try going back and changing one."),
            SettingsStorageException => (
                StatusCodes.Status500InternalServerError,
                "Your settings couldn't be read or saved. Check the server log for details."),
            BadHttpRequestException badRequest => (badRequest.StatusCode, "The request was not valid."),
            _ => (StatusCodes.Status500InternalServerError, "Something went wrong on our side. Please try again."),
        };

        context.Response.StatusCode = status;

        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = { Status = status, Detail = detail },
        });
    }
}

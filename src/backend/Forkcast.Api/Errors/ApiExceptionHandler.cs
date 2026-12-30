using Forkcast.Application.Accounts;
using Forkcast.Application.Mealie;
using Forkcast.Application.Settings;
using Forkcast.Domain;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Forkcast.Api.Errors;

public sealed class ApiExceptionHandler(IProblemDetailsService problemDetails) : IExceptionHandler
{
    public const string InvalidRequestDetail = "The request was not valid.";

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
            MealieTokenRequiredException { AllowingUntrustedCertificates: true } => (
                StatusCodes.Status400BadRequest,
                "Enter the API token again to allow untrusted certificates."),
            MealieTokenRequiredException => (
                StatusCodes.Status400BadRequest,
                "Enter the API token for this Mealie address."),
            MealieConnectionException { Failure: MealieFailure.Unreachable } => (
                StatusCodes.Status502BadGateway,
                "Can't reach Mealie at that address."),
            MealieConnectionException { Failure: MealieFailure.SecureConnectionFailed } => (
                StatusCodes.Status502BadGateway,
                "Couldn't make a secure connection to that address. "
                + "Check that it uses https, or allow untrusted certificates if its certificate is self-signed."),
            MealieConnectionException { Failure: MealieFailure.TokenRejected } => (
                StatusCodes.Status422UnprocessableEntity,
                "Mealie didn't accept the API token."),
            MealieConnectionException { Failure: MealieFailure.Redirected } => (
                StatusCodes.Status422UnprocessableEntity,
                "That address redirects somewhere else. Use the final address."),
            MealieConnectionException { Failure: MealieFailure.NotMealie } => (
                StatusCodes.Status502BadGateway,
                "That address didn't answer like Mealie."),
            MealieConnectionException { Failure: MealieFailure.ImportFailed } => (
                StatusCodes.Status422UnprocessableEntity,
                "Mealie couldn't import this recipe from its site."),
            MealieConnectionException { Failure: MealieFailure.ImportTimedOut } => (
                StatusCodes.Status504GatewayTimeout,
                "Mealie is taking too long. It may still add the recipe, so check there before trying again."),
            MealieConnectionException { Failure: MealieFailure.TaggingFailed } => (
                StatusCodes.Status502BadGateway,
                "The recipe was added to Mealie, but the \"forkcast\" tag couldn't be."),
            MealieNotConfiguredException => (
                StatusCodes.Status409Conflict,
                "Connect Mealie in the settings first."),
            SettingsStorageException => (
                StatusCodes.Status500InternalServerError,
                "Your settings couldn't be read or saved. Check the server log for details."),
            AccountExistsException => (
                StatusCodes.Status409Conflict,
                "An account already exists. Log in instead."),
            AccountStorageException => (
                StatusCodes.Status500InternalServerError,
                "Your account couldn't be read or saved. Check the server log for details."),
            BadHttpRequestException badRequest => (badRequest.StatusCode, InvalidRequestDetail),
            _ => (StatusCodes.Status500InternalServerError, "Something went wrong on our side. Please try again."),
        };

        context.Response.StatusCode = status;

        var problem = exception is MealieTokenRequiredException
            ? new HttpValidationProblemDetails(new Dictionary<string, string[]> { ["mealie.token"] = [detail] })
            : new ProblemDetails();
        problem.Status = status;
        problem.Detail = detail;

        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = problem,
        });
    }
}

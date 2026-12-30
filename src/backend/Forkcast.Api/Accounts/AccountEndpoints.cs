using System.Security.Claims;
using Forkcast.Application.Accounts;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace Forkcast.Api.Accounts;

public static class AccountEndpoints
{
    public const string AttemptsPolicy = "account-attempts";

    private const string WrongLoginDetail = "That username or password isn't right.";

    public static void MapAccountEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/session", GetAsync).AllowAnonymous();
        endpoints.MapPost("/api/setup", SetUpAsync).AllowAnonymous().RequireRateLimiting(AttemptsPolicy);
        endpoints.MapPost("/api/session", LogInAsync).AllowAnonymous().RequireRateLimiting(AttemptsPolicy);
        endpoints.MapDelete("/api/session", (Delegate)LogOutAsync);
    }

    private static async Task<IResult> GetAsync(
        ClaimsPrincipal user, AccountService service, CancellationToken cancellationToken) =>
        Results.Ok(new SessionResponse(
            SetupRequired: !await service.HasAccountAsync(cancellationToken), user.Identity?.Name));

    private static async Task<IResult> SetUpAsync(
        SetupRequest request, AccountService service, HttpContext context, CancellationToken cancellationToken)
    {
        var errors = request.GetErrors();
        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors, detail: string.Join(' ', errors.Values.SelectMany(e => e)));
        }

        var account = await service.CreateFirstAsync(request.UserName!, request.Password!, cancellationToken);
        return await SignInAsync(context, account);
    }

    private static async Task<IResult> LogInAsync(
        LoginRequest request, AccountService service, HttpContext context, CancellationToken cancellationToken)
    {
        var errors = request.GetErrors();
        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors, detail: string.Join(' ', errors.Values.SelectMany(e => e)));
        }

        var account = await service.AuthenticateAsync(request.UserName!, request.Password!, cancellationToken);
        return account is null
            ? Results.Problem(statusCode: StatusCodes.Status401Unauthorized, detail: WrongLoginDetail)
            : await SignInAsync(context, account);
    }

    private static async Task<IResult> LogOutAsync(HttpContext context)
    {
        await context.SignOutAsync();
        return Results.NoContent();
    }

    private static async Task<IResult> SignInAsync(HttpContext context, Account account)
    {
        var identity = new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, account.Id.ToString()), new Claim(ClaimTypes.Name, account.UserName)],
            CookieAuthenticationDefaults.AuthenticationScheme);

        await context.SignInAsync(new ClaimsPrincipal(identity), new AuthenticationProperties { IsPersistent = true });
        return Results.Ok(new SessionResponse(SetupRequired: false, account.UserName));
    }
}

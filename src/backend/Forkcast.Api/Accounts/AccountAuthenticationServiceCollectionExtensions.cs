using System.Security.Claims;
using Forkcast.Application.Accounts;
using Forkcast.Infrastructure.Accounts;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.AspNetCore.DataProtection.Repositories;
using Microsoft.AspNetCore.RateLimiting;

namespace Forkcast.Api.Accounts;

public static class AccountAuthenticationServiceCollectionExtensions
{
    private const int AttemptsPerMinute = 10;
    private const string LoginRequiredDetail = "Please log in to continue.";
    private const string TooManyAttemptsDetail = "Too many attempts. Wait a minute and try again.";

    public static IServiceCollection AddAccountAuthentication(this IServiceCollection services)
    {
        services.AddDataProtection().SetApplicationName("forkcast");
        services.AddOptions<KeyManagementOptions>().Configure<AccountStorageOptions, ILoggerFactory>(
            (options, accounts, loggers) =>
                options.XmlRepository = new FileSystemXmlRepository(CreateKeysDirectory(accounts), loggers));

        services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(options =>
        {
            options.Cookie.Name = "forkcast.session";
            options.Cookie.HttpOnly = true;
            options.Cookie.SameSite = SameSiteMode.Strict;
            options.ExpireTimeSpan = TimeSpan.FromDays(30);
            options.SlidingExpiration = true;
            options.Events.OnCheckSlidingExpiration = context =>
            {
                context.ShouldRenew = context.ElapsedTime >= TimeSpan.FromDays(1);
                return Task.CompletedTask;
            };
            options.Events.OnRedirectToLogin = context => Results
                .Problem(statusCode: StatusCodes.Status401Unauthorized, detail: LoginRequiredDetail)
                .ExecuteAsync(context.HttpContext);
            options.Events.OnValidatePrincipal = RejectDeletedAccountAsync;
        });

        services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

        services.AddRateLimiter(options =>
        {
            options.AddFixedWindowLimiter(AccountEndpoints.AttemptsPolicy, limiter =>
            {
                limiter.PermitLimit = AttemptsPerMinute;
                limiter.Window = TimeSpan.FromMinutes(1);
            });
            options.OnRejected = async (context, _) => await Results
                .Problem(statusCode: StatusCodes.Status429TooManyRequests, detail: TooManyAttemptsDetail)
                .ExecuteAsync(context.HttpContext);
        });

        return services;
    }

    private static DirectoryInfo CreateKeysDirectory(AccountStorageOptions accounts)
    {
        var path = Path.Combine(Path.GetDirectoryName(accounts.Path)!, "keys");
        if (OperatingSystem.IsWindows())
        {
            return Directory.CreateDirectory(path);
        }

        const UnixFileMode ownerOnly = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;
        var directory = Directory.CreateDirectory(path, ownerOnly);
        File.SetUnixFileMode(path, ownerOnly);
        return directory;
    }

    private static async Task RejectDeletedAccountAsync(CookieValidatePrincipalContext context)
    {
        var accounts = context.HttpContext.RequestServices.GetRequiredService<AccountService>();
        if (!Guid.TryParse(context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
            || await accounts.FindAsync(id, context.HttpContext.RequestAborted) is null)
        {
            context.RejectPrincipal();
        }
    }
}

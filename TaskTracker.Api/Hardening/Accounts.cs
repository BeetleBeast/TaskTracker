using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskTracker.Api.Data;
using TaskTracker.Api.Model;

namespace TaskTracker.Api.Hardening;

/// <summary>Settings for sign-in accounts. They are off unless <see cref="EnabledKey"/> is true.</summary>
public static class AccountDefaults
{
    public const string EnabledKey = "Auth:Accounts:Enabled";

    /// <summary>Where Identity's endpoints and <c>logout</c> are mapped.</summary>
    public const string Prefix = "/api/account";

    /// <summary>The session cookie set by <c>POST /api/account/login?useCookies=true</c>.</summary>
    public const string CookieName = "tt_session";

    /// <summary>The rate-limit policy on the account endpoints (<c>Auth:LoginAttemptsPerMinute</c>, default 5).</summary>
    public const string LoginRateLimitPolicy = "login";

    /// <summary>Attempts per minute per client address allowed by <see cref="LoginRateLimitPolicy"/>.</summary>
    public const string LoginAttemptsKey = "Auth:LoginAttemptsPerMinute";

    public static bool IsEnabled(IConfiguration configuration) => configuration.GetValue<bool>(EnabledKey);
}

/// <summary>Registers ASP.NET Core Identity for <see cref="AppUser"/>.</summary>
public static class AccountsExtensions
{
    /// <summary>
    /// Adds the user and sign-in managers over <see cref="TaskDbContext"/> and the session cookie: passwords need
    /// 12 characters and nothing else, and an email belongs to one account. Harmless while accounts are off, since
    /// no endpoint signs anyone in and no policy accepts the cookie.
    /// </summary>
    /// <remarks>
    /// Not <c>AddIdentityApiEndpoints</c>: that makes Identity's bearer-or-cookie scheme the default, which would
    /// replace the API-key scheme. Only the cookies are added; the policies name the schemes they accept.
    /// </remarks>
    public static IServiceCollection AddAccounts(this IServiceCollection services)
    {
        services.AddAuthentication().AddIdentityCookies();
        services.ConfigureApplicationCookie(cookie =>
        {
            cookie.Cookie.Name = AccountDefaults.CookieName;
            cookie.Cookie.HttpOnly = true;
            cookie.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            cookie.Cookie.SameSite = SameSiteMode.Strict;
            cookie.ExpireTimeSpan = TimeSpan.FromDays(30);
            cookie.SlidingExpiration = true;
            // An API answers 401/403, never a redirect to a login page. Status only: in a policy that also
            // accepts an API key, the API-key handler writes the problem+json body.
            cookie.Events.OnRedirectToLogin = context =>
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return Task.CompletedTask;
            };
            cookie.Events.OnRedirectToAccessDenied = context =>
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                return Task.CompletedTask;
            };
        });

        services.AddIdentityCore<AppUser>(options =>
            {
                options.Password.RequiredLength = 12;
                options.Password.RequireDigit = false;
                options.Password.RequireLowercase = false;
                options.Password.RequireUppercase = false;
                options.Password.RequireNonAlphanumeric = false;
                options.User.RequireUniqueEmail = true;
            })
            .AddEntityFrameworkStores<TaskDbContext>()
            .AddApiEndpoints(); // sign-in manager, token providers and the (unused) email sender MapIdentityApi needs
        return services;
    }
}

/// <summary>
/// Command-line account management: <c>dotnet TaskTracker.Api.dll create-user &lt;email&gt;</c> reads the password
/// from one line of standard input, so it never appears in a command line or a committed file.
/// </summary>
public static class AccountTool
{
    /// <returns>0 on success, 1 on any failure (the reason is written to <paramref name="output"/>).</returns>
    public static async Task<int> RunAsync(string[] args, TextReader input, TextWriter output, IServiceProvider services)
    {
        if (args is not (["create-user", _] or ["create-user", _, "--own-existing"]))
        {
            await output.WriteLineAsync("Usage: create-user <email> [--own-existing]   (the password is read from standard input)");
            return 1;
        }
        var email = args[1];
        var ownExisting = args.Length == 3;

        var password = await input.ReadLineAsync();
        if (string.IsNullOrEmpty(password))
        {
            await output.WriteLineAsync("No password given: write it as one line on standard input.");
            return 1;
        }

        using var scope = services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var result = await users.CreateAsync(new AppUser { UserName = email, Email = email }, password);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                await output.WriteLineAsync(error.Description);
            return 1;
        }

        await output.WriteLineAsync($"Created {email}.");

        if (ownExisting)
        {
            var user = (await users.FindByEmailAsync(email))!;
            var db = scope.ServiceProvider.GetRequiredService<TaskDbContext>();
            var adopted = await db.Tasks.Where(t => t.OwnerId == null).ExecuteUpdateAsync(s => s.SetProperty(t => t.OwnerId, user.Id))
                + await db.Groups.Where(g => g.OwnerId == null).ExecuteUpdateAsync(s => s.SetProperty(g => g.OwnerId, user.Id))
                + await db.Milestones.Where(m => m.OwnerId == null).ExecuteUpdateAsync(s => s.SetProperty(m => m.OwnerId, user.Id));
            await output.WriteLineAsync($"{email} now owns {adopted} existing rows.");
        }
        return 0;
    }
}

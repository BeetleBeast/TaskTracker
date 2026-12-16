using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.AspNetCore.DataProtection.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using TaskTracker.Api.Data;
using TaskTracker.Api.Dtos;
using TaskTracker.Api.Model;
using TaskTracker.Api.Service;

namespace TaskTracker.Api.Hardening;

/// <summary>Settings for sign-in accounts. They are off unless <see cref="EnabledKey"/> is true.</summary>
public static class AccountDefaults
{
    public const string EnabledKey = "Auth:Accounts:Enabled";

    /// <summary>The claim naming the account on a credential that is not the session cookie.</summary>
    public const string AccountIdClaim = "tt_account";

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

public static class AccountStatus
{
    /// <summary>
    /// Whether the account was switched off (<c>disable-user</c>). A lock after too many wrong passwords ends by
    /// itself and switches nothing off.
    /// </summary>
    public static bool IsDisabled(AppUser user) => user.LockoutEnd == DateTimeOffset.MaxValue;

    /// <summary>Whether the account was asked for on the sign-in screen and is still to be approved.</summary>
    public static bool IsWaiting(AppUser user) => user.RequestedAt is not null;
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
        services.AddAuthentication()
            .AddScheme<AuthenticationSchemeOptions, DeviceTokenAuthenticationHandler>(DeviceTokenDefaults.Scheme, null);
        services.AddSignInKeys();
        // Checked on every request, so a changed password or a disabled account ends a session at once.
        services.Configure<SecurityStampValidatorOptions>(options => options.ValidationInterval = TimeSpan.Zero);
        services.AddHostedService<OwnerlessRowsWarning>();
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
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
            })
            .AddEntityFrameworkStores<TaskDbContext>()
            .AddErrorDescriber<LocalizedIdentityErrors>()
            .AddApiEndpoints(); // sign-in manager, token providers and the (unused) email sender MapIdentityApi needs
        return services;
    }

    // The keys that sign the session cookie. A container forgets its own disk when it is rebuilt, so
    // DataProtection:KeysPath keeps them on a volume and nobody is signed out. Unset: the framework's default place.
    private static void AddSignInKeys(this IServiceCollection services)
    {
        const string key = "DataProtection:KeysPath";
        services.AddDataProtection();
        services.AddOptions<KeyManagementOptions>().Configure<IConfiguration, ILoggerFactory>((keys, configuration, logger) =>
        {
            if (configuration[key] is { Length: > 0 } path)
                keys.XmlRepository = new FileSystemXmlRepository(new DirectoryInfo(path), logger);
        });
        services.AddOptions<DataProtectionOptions>().Configure<IConfiguration>((protection, configuration) =>
        {
            if (configuration[key] is { Length: > 0 })
                protection.ApplicationDiscriminator = "TaskTracker";
        });
    }
}

/// <summary>
/// Command-line account management, run as <c>dotnet TaskTracker.Api.dll &lt;command&gt; &lt;email&gt;</c>. A password
/// is read from one line of standard input, so it never appears in a command line or a committed file.
/// </summary>
public static class AccountTool
{
    private const string Usage = """
        Usage:
          create-user <email> [--own-existing] [--username <name>]
                                                 the password is read from standard input
          adopt-rows <email>                     gives the account everything that has no owner
          reset-password <email>                 the password is read from standard input
          disable-user <email>                   signs the account out everywhere; its rows stay
          enable-user <email>
          delete-user <email> [--yes]            without --yes it only says what would be deleted
          list-projects <email>                  the shared projects the account owns, with their ids
          hand-over <owner-email> <group-id> <new-owner-email>
                                                 gives a shared project to one of its members
        """;

    /// <summary>
    /// Anything but a setting of the server (<c>--urls</c>, <c>urls=…</c>), so a misspelled command prints the usage
    /// text instead of starting a second server. Asking for help is a command too.
    /// </summary>
    public static bool IsCommand(string word) =>
        word is "--help" or "-h" or "-?" or "/?" || !(word.StartsWith('-') || word.StartsWith('/') || word.Contains('='));

    /// <returns>0 on success, 1 on any failure (the reason is written to <paramref name="output"/>).</returns>
    public static async Task<int> RunAsync(string[] args, TextReader input, TextWriter output, IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        // Outside a request nothing is filtered by account, so every query here names the owner it means.
        var db = scope.ServiceProvider.GetRequiredService<TaskDbContext>();

        return args switch
        {
            ["create-user", var email, .. var options] => await CreateAsync(email, options, input, output, users, db),
            ["adopt-rows", var email] => await ForAccountAsync(email, output, users, async user =>
            {
                await output.WriteLineAsync($"{user.Email} now owns {await AdoptAsync(user.Id, db)} more rows.");
                return 0;
            }),
            ["reset-password", var email] => await ForAccountAsync(email, output, users,
                user => ResetPasswordAsync(user, input, output, users)),
            ["disable-user", var email] => await ForAccountAsync(email, output, users, user => DisableAsync(user, output, users)),
            ["enable-user", var email] => await ForAccountAsync(email, output, users, user => EnableAsync(user, output, users)),
            ["delete-user", var email] => await ForAccountAsync(email, output, users, user => CountAsync(user, output, db)),
            ["delete-user", var email, "--yes"] => await ForAccountAsync(email, output, users,
                user => DeleteAsync(user, output, users, db)),
            ["list-projects", var email] => await ForAccountAsync(email, output, users, user => ListProjectsAsync(user, output, db)),
            ["hand-over", var email, var group, var to] => await ForAccountAsync(email, output, users,
                owner => ForAccountAsync(to, output, users,
                    newOwner => HandOverAsync(owner, group, newOwner, output, db, scope.ServiceProvider.GetRequiredService<Handover>()))),
            _ => await FailAsync(output, Usage),
        };
    }

    private static async Task<int> FailAsync(TextWriter output, string reason)
    {
        await output.WriteLineAsync(reason);
        return 1;
    }

    private static async Task<int> ForAccountAsync(string email, TextWriter output, UserManager<AppUser> users, Func<AppUser, Task<int>> work) =>
        await users.FindByEmailAsync(email) is { } user ? await work(user) : await FailAsync(output, $"There is no account {email}.");

    private static async Task<string?> ReadPasswordAsync(TextReader input, TextWriter output)
    {
        var password = await input.ReadLineAsync();
        if (!string.IsNullOrEmpty(password)) return password;
        await output.WriteLineAsync("No password given: write it as one line on standard input.");
        return null;
    }

    private static async Task<int> ReportAsync(IdentityResult result, TextWriter output, string done)
    {
        if (result.Succeeded)
        {
            await output.WriteLineAsync(done);
            return 0;
        }
        foreach (var error in result.Errors)
            await output.WriteLineAsync(error.Description);
        return 1;
    }

    private static async Task<int> CreateAsync(
        string email, string[] options, TextReader input, TextWriter output, UserManager<AppUser> users, TaskDbContext db)
    {
        var ownExisting = false;
        string? username = null;
        for (var i = 0; i < options.Length; i++)
        {
            if (options[i] == "--own-existing") ownExisting = true;
            else if (options[i] == "--username" && i + 1 < options.Length) username = options[++i];
            else return await FailAsync(output, Usage);
        }

        // Checked before the account exists, so a refused username leaves nothing half made.
        if (username is not null && await UsernameProblemAsync(username, db) is { } problem)
            return await FailAsync(output, problem);

        if (await ReadPasswordAsync(input, output) is not { } password) return 1;

        var result = await users.CreateAsync(new AppUser { UserName = email, Email = email, Handle = username }, password);
        var created = username is null ? $"Created {email}." : $"Created {email} with the username {username}.";
        if (await ReportAsync(result, output, created) != 0) return 1;

        if (ownExisting)
        {
            var adopted = await AdoptAsync((await users.FindByEmailAsync(email))!.Id, db);
            await output.WriteLineAsync($"{email} now owns {adopted} existing rows.");
        }
        return 0;
    }

    /// <summary>What is wrong with how a username is written, or null. The same rules as choosing one in the app.</summary>
    internal static string? UsernameRuleProblem(string username)
    {
        var request = new UsernameRequest { Username = username };
        var problems = new List<ValidationResult>();
        return Validator.TryValidateObject(request, new ValidationContext(request), problems, validateAllProperties: true)
            ? null
            : problems[0].ErrorMessage;
    }

    private static async Task<string?> UsernameProblemAsync(string username, TaskDbContext db)
    {
        if (UsernameRuleProblem(username) is { } rule) return rule;
        return await db.Users.AnyAsync(u => u.Handle == username) ? Messages.UsernameTaken(username) : null;
    }

    // Everything without an owner, all of it or none of it.
    private static async Task<int> AdoptAsync(string id, TaskDbContext db)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        var adopted = await db.Tasks.Where(t => t.OwnerId == null).ExecuteUpdateAsync(s => s.SetProperty(t => t.OwnerId, id))
            + await db.Groups.Where(g => g.OwnerId == null).ExecuteUpdateAsync(s => s.SetProperty(g => g.OwnerId, id))
            + await db.Milestones.Where(m => m.OwnerId == null).ExecuteUpdateAsync(s => s.SetProperty(m => m.OwnerId, id))
            + await db.CalendarFeeds.Where(f => f.OwnerId == null).ExecuteUpdateAsync(s => s.SetProperty(f => f.OwnerId, id));
        await transaction.CommitAsync();
        return adopted;
    }

    private static async Task<int> ResetPasswordAsync(AppUser user, TextReader input, TextWriter output, UserManager<AppUser> users)
    {
        if (await ReadPasswordAsync(input, output) is not { } password) return 1;

        // Checks the password before changing anything, and renews the security stamp, which ends every session.
        var token = await users.GeneratePasswordResetTokenAsync(user);
        var result = await users.ResetPasswordAsync(user, token, password);
        if (result.Succeeded && !AccountStatus.IsDisabled(user))
        {
            await users.SetLockoutEndDateAsync(user, null); // a lock from wrong passwords is lifted with the password
            await users.ResetAccessFailedCountAsync(user);
        }
        return await ReportAsync(result, output, $"Changed the password of {user.Email}. It is signed out everywhere.");
    }

    private static async Task<int> DisableAsync(AppUser user, TextWriter output, UserManager<AppUser> users)
    {
        user.RequestedAt = null; // switched off on purpose: no longer a request to answer
        await users.SetLockoutEnabledAsync(user, true);
        await users.SetLockoutEndDateAsync(user, DateTimeOffset.MaxValue);
        var result = await users.UpdateSecurityStampAsync(user);
        return await ReportAsync(result, output, $"Disabled {user.Email}. Nothing of it was deleted.");
    }

    private static async Task<int> EnableAsync(AppUser user, TextWriter output, UserManager<AppUser> users)
    {
        var waiting = AccountStatus.IsWaiting(user);
        user.RequestedAt = null;
        await users.ResetAccessFailedCountAsync(user);
        var result = await users.SetLockoutEndDateAsync(user, null);
        return await ReportAsync(result, output, $"{(waiting ? "Approved" : "Enabled")} {user.Email}.");
    }

    private static async Task<string> DescribeAsync(AppUser user, TaskDbContext db) =>
        $"{user.Email}: {await db.Tasks.CountAsync(t => t.OwnerId == user.Id)} tasks, "
        + $"{await db.Groups.CountAsync(g => g.OwnerId == user.Id)} groups, "
        + $"{await db.Milestones.CountAsync(m => m.OwnerId == user.Id)} milestones";

    // The groups of the account that somebody else is a member of.
    private static async Task<List<(int Id, string Name)>> ProjectsAsync(string userId, TaskDbContext db) =>
        (await db.Groups.Where(g => g.OwnerId == userId && db.GroupMembers.Any(m => m.GroupId == g.Id))
            .OrderBy(g => g.Id).Select(g => new { g.Id, g.Name }).ToListAsync())
        .Select(g => (g.Id, g.Name)).ToList();

    private static async Task<int> ListProjectsAsync(AppUser user, TextWriter output, TaskDbContext db)
    {
        var projects = await ProjectsAsync(user.Id, db);
        if (projects.Count == 0)
            await output.WriteLineAsync($"{user.Email} owns no shared projects.");
        foreach (var (id, name) in projects)
        {
            var members = await (
                    from member in db.GroupMembers
                    join person in db.Users on member.UserId equals person.Id
                    where member.GroupId == id
                    orderby person.Email
                    select new { person.Email, member.CoOwner })
                .ToListAsync();
            await output.WriteLineAsync(
                $"{id}  {name}  (with {string.Join(", ", members.Select(m => m.CoOwner ? $"{m.Email} as co-owner" : m.Email))})");
        }
        return 0;
    }

    private static async Task<int> HandOverAsync(
        AppUser owner, string group, AppUser newOwner, TextWriter output, TaskDbContext db, Handover handover)
    {
        if (!int.TryParse(group, out var id) || (await ProjectsAsync(owner.Id, db)).All(p => p.Id != id))
            return await FailAsync(output, $"{owner.Email} owns no shared project {group}. See list-projects.");

        var result = await handover.RunAsync(id, newOwner.Id);
        if (result.Problem is { } problem)
            return await FailAsync(output, problem.Detail ?? string.Join(" ", problem.Errors.Values.SelectMany(m => m)));

        await output.WriteLineAsync($"{newOwner.Email} now owns project {id}; {owner.Email} stays on as co-owner.");
        return 0;
    }

    // Why the account can't be deleted yet, or null when it can.
    private static async Task<string?> OwnsSharedAsync(AppUser user, TaskDbContext db) =>
        await ProjectsAsync(user.Id, db) is { Count: > 0 } projects
            ? $"{user.Email} owns shared projects other people are in: {string.Join(", ", projects.Select(p => $"{p.Id} {p.Name}"))}. "
                + "Nothing was deleted. Give them to a member first (hand-over), or remove the members."
            : null;

    private static async Task<int> CountAsync(AppUser user, TextWriter output, TaskDbContext db)
    {
        if (await OwnsSharedAsync(user, db) is { } shared) return await FailAsync(output, shared);

        await output.WriteLineAsync($"{await DescribeAsync(user, db)}.");
        await output.WriteLineAsync("Nothing was deleted. Add --yes to delete them and the account; this cannot be undone.");
        return 0;
    }

    private static async Task<int> DeleteAsync(AppUser user, TextWriter output, UserManager<AppUser> users, TaskDbContext db)
    {
        if (await OwnsSharedAsync(user, db) is { } shared) return await FailAsync(output, shared);

        var what = await DescribeAsync(user, db);
        await using var transaction = await db.Database.BeginTransactionAsync();

        var tasks = db.Tasks.Where(t => t.OwnerId == user.Id).Select(t => t.Id);
        await db.Dependencies.Where(d => tasks.Contains(d.TaskId) || tasks.Contains(d.BlockedById)).ExecuteDeleteAsync();
        await db.Tasks.Where(t => t.OwnerId == user.Id).ExecuteDeleteAsync(); // notes, completions and memberships go with them
        await db.Milestones.Where(m => m.OwnerId == user.Id).ExecuteDeleteAsync();
        await db.Groups.Where(g => g.OwnerId == user.Id).ExecuteDeleteAsync();
        await db.CalendarFeeds.Where(f => f.OwnerId == user.Id).ExecuteDeleteAsync();

        var result = await users.DeleteAsync(user); // signed-in phones go with the account
        if (result.Succeeded)
            await transaction.CommitAsync();
        return await ReportAsync(result, output, $"Deleted {what}, and the account.");
    }
}

/// <summary>
/// With accounts on, a row without an owner is seen by nobody. Says at start how many there are, so they are not
/// taken for lost.
/// </summary>
public sealed class OwnerlessRowsWarning(IServiceScopeFactory scopes, IConfiguration configuration, ILogger<OwnerlessRowsWarning> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!AccountDefaults.IsEnabled(configuration)) return;
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<TaskDbContext>();

            // Not pooled, as in SchemaStartupCheck: a database that is still starting must not fail later requests.
            var options = new SqlConnectionStringBuilder(db.Database.GetConnectionString()) { Pooling = false };
            await using var connection = new SqlConnection(options.ConnectionString);
            await connection.OpenAsync(stoppingToken);

            await using var command = new SqlCommand("""
                SELECT (SELECT COUNT(*) FROM Tasks WHERE OwnerId IS NULL),
                       (SELECT COUNT(*) FROM Groups WHERE OwnerId IS NULL),
                       (SELECT COUNT(*) FROM Milestones WHERE OwnerId IS NULL)
                """, connection);
            await using var reader = await command.ExecuteReaderAsync(stoppingToken);
            await reader.ReadAsync(stoppingToken);
            var (tasks, groups, milestones) = (reader.GetInt32(0), reader.GetInt32(1), reader.GetInt32(2));

            if (tasks + groups + milestones > 0)
                logger.LogWarning(
                    "{Tasks} tasks, {Groups} groups and {Milestones} milestones have no owner, so nobody sees them while accounts are on. "
                    + "adopt-rows <email> gives them to an account.",
                    tasks, groups, milestones);
        }
        catch (Exception error)
        {
            logger.LogDebug(error, "Could not count rows without an owner at start.");
        }
    }
}

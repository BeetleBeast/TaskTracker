using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskTracker.Api.Data;
using TaskTracker.Api.Infrastructure;
using TaskTracker.Api.Model;

namespace TaskTracker.Api.Hardening;

/// <summary>Settings and limits of asking for an account on the sign-in screen.</summary>
public static class SignUpDefaults
{
    /// <summary>The email of the account that approves requests. Without such an account, sign-up is closed.</summary>
    public const string AdminEmailKey = "Auth:Accounts:AdminEmail";

    /// <summary>Requests per minute per client address allowed by <see cref="RateLimitPolicy"/>.</summary>
    public const string AttemptsKey = "Auth:SignUpAttemptsPerMinute";

    /// <summary>Its own limit, so that asking for accounts never uses up anyone's sign-in attempts.</summary>
    public const string RateLimitPolicy = "signup";

    public const int MaxWaiting = 10;
}

public static class Admins
{
    /// <summary>The id of the active account the setting names, or null when there is none.</summary>
    public static async Task<string?> IdAsync(TaskDbContext db, IConfiguration configuration, CancellationToken ct)
    {
        var email = configuration[SignUpDefaults.AdminEmailKey]?.Trim();
        if (string.IsNullOrEmpty(email)) return null;

        var normalised = email.ToUpperInvariant(); // as Identity stores NormalizedEmail
        return await db.Users
            .Where(u => u.NormalizedEmail == normalised && u.LockoutEnd != DateTimeOffset.MaxValue)
            .Select(u => u.Id)
            .SingleOrDefaultAsync(ct);
    }
}

/// <summary>
/// The admin's list under <c>/api/account/requests</c>: who is waiting, and approving or declining one. It takes a
/// sign-in (browser or phone), never an API key, and answers 404 to any account that is not the admin's.
/// </summary>
internal static class SignUpRequestEndpoints
{
    private sealed record WaitingAccount(string Id, string Email, string? Username, DateTime RequestedAt);

    public static void MapSignUpRequests(this RouteGroupBuilder account)
    {
        var signedIn = new AuthorizationPolicyBuilder(IdentityConstants.ApplicationScheme, DeviceTokenDefaults.Scheme)
            .RequireAuthenticatedUser()
            .Build();
        var requests = account.MapGroup("/requests").RequireAuthorization(signedIn);
        requests.AddEndpointFilter(async (context, next) =>
        {
            var services = context.HttpContext.RequestServices;
            var admin = await Admins.IdAsync(
                services.GetRequiredService<TaskDbContext>(), services.GetRequiredService<IConfiguration>(),
                context.HttpContext.RequestAborted);
            return admin is not null && admin == services.GetRequiredService<ICurrentUser>().Id
                ? await next(context)
                : Results.NotFound();
        });

        requests.MapGet("", async (TaskDbContext db, CancellationToken ct) =>
            await db.Users
                .Where(u => u.RequestedAt != null)
                .OrderBy(u => u.RequestedAt).ThenBy(u => u.Id)
                .Select(u => new WaitingAccount(u.Id, u.Email!, u.Handle, u.RequestedAt!.Value))
                .ToListAsync(ct));

        requests.MapPost("/{id}/approve", async (string id, UserManager<AppUser> users) =>
        {
            if (await WaitingAsync(users, id) is not { } user) return Results.NotFound();
            user.RequestedAt = null;
            user.LockoutEnd = null;
            user.AccessFailedCount = 0;
            // Fails when it was handled in the meantime: the account is not as it was read.
            return (await users.UpdateAsync(user)).Succeeded ? Results.NoContent() : Results.NotFound();
        });

        requests.MapDelete("/{id}", async (string id, UserManager<AppUser> users) =>
            await WaitingAsync(users, id) is { } user && (await users.DeleteAsync(user)).Succeeded
                ? Results.NoContent()
                : Results.NotFound());
    }

    private static async Task<AppUser?> WaitingAsync(UserManager<AppUser> users, string id) =>
        await users.FindByIdAsync(id) is { } user && AccountStatus.IsWaiting(user) ? user : null;
}

/// <summary><c>GET</c> and <c>POST /api/account/signup</c>: asking for an account, with no sign-in.</summary>
internal static class SignUpEndpoints
{
    private const int MinPasswordLength = 12;

    // One request at a time between the looks and the insert, so two at once cannot both take the last place.
    private static readonly SemaphoreSlim Gate = new(1, 1);

    private sealed record SignUpRequest(string? Email, string? Username, string? Password);

    public static void MapSignUp(this RouteGroupBuilder account)
    {
        account.MapGet("/signup", async (TaskDbContext db, IConfiguration configuration, CancellationToken ct) =>
                await Admins.IdAsync(db, configuration, ct) is null ? Results.NotFound() : Results.NoContent())
            .AllowAnonymous();

        account.MapPost("/signup", SignUpAsync)
            .AllowAnonymous()
            .RequireRateLimiting(SignUpDefaults.RateLimitPolicy);
    }

    // Accepted says only "waiting for approval": the same for a new email and for one that already has an account.
    private static async Task<IResult> SignUpAsync(
        SignUpRequest request, TaskDbContext db, UserManager<AppUser> users, IConfiguration configuration,
        TimeProvider time, CancellationToken ct)
    {
        if (await Admins.IdAsync(db, configuration, ct) is null) return Results.NotFound();

        var email = request.Email?.Trim() ?? "";
        var username = request.Username?.Trim() ?? "";
        var password = request.Password ?? "";
        if (email.Length > 256 || !new EmailAddressAttribute().IsValid(email)) return Invalid("Enter an email address.");
        if (AccountTool.UsernameRuleProblem(username) is { } rule) return Invalid(rule);
        if (password.Length < MinPasswordLength) return Invalid($"The password needs at least {MinPasswordLength} characters.");

        await Gate.WaitAsync(ct);
        try
        {
            if (await db.Users.SingleOrDefaultAsync(u => u.Handle == username, ct) is { } holder)
                return await IsSameRequestAsync(users, holder, email, password) ? Results.Accepted() : Taken(username);

            if (await db.Users.CountAsync(u => u.RequestedAt != null, ct) >= SignUpDefaults.MaxWaiting)
                return Refused("No more requests can be taken for now. Try again later.");

            var user = new AppUser
            {
                UserName = email,
                Email = email,
                Handle = username,
                RequestedAt = time.GetLocalNow().DateTime,
                LockoutEnd = DateTimeOffset.MaxValue, // switched off until it is approved
            };
            if (await users.FindByEmailAsync(email) is not null)
            {
                users.PasswordHasher.HashPassword(user, password); // so that this answer takes about as long
                return Results.Accepted();
            }

            var result = await users.CreateAsync(user, password);
            if (result.Succeeded || result.Errors.Any(e => e.Code is "DuplicateUserName" or "DuplicateEmail"))
                return Results.Accepted();
            return Invalid(result.Errors.First().Description);
        }
        catch (DbUpdateException)
        {
            return Taken(username); // taken in the meantime by something outside this gate
        }
        finally
        {
            Gate.Release();
        }
    }

    // The form sent a second time. It takes the password, so it tells nobody whose username this is.
    private static async Task<bool> IsSameRequestAsync(UserManager<AppUser> users, AppUser holder, string email, string password) =>
        AccountStatus.IsWaiting(holder)
        && holder.NormalizedEmail == users.NormalizeEmail(email)
        && await users.CheckPasswordAsync(holder, password);

    private static IResult Invalid(string detail) =>
        Results.Problem(title: "Bad request", detail: detail, statusCode: StatusCodes.Status400BadRequest);

    private static IResult Refused(string detail) =>
        Results.Problem(title: "Conflict", detail: detail, statusCode: StatusCodes.Status409Conflict);

    private static IResult Taken(string username) => Refused($"The username {username} is taken.");
}

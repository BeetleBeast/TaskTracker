using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TaskTracker.Api.Data;
using TaskTracker.Api.Model;

namespace TaskTracker.Api.Hardening;

/// <summary>
/// The sign-in of a phone app, which can't use the session cookie: it swaps the password once for a secret it keeps
/// and sends as <c>Authorization: Bearer</c>. The secret ends when it goes unused, is signed out, or the account's
/// password changes or the account is disabled.
/// </summary>
public static class DeviceTokenDefaults
{
    public const string Scheme = "DeviceToken";

    /// <summary>A token not used for this long is void.</summary>
    public static readonly TimeSpan Unused = TimeSpan.FromDays(90);

    private const string Prefix = "Bearer ";

    /// <summary>A new secret: 32 random bytes, safe in a header.</summary>
    public static string NewToken() =>
        Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    /// <summary>What the database keeps of a secret.</summary>
    public static byte[] Hash(string token) => SHA256.HashData(Encoding.UTF8.GetBytes(token));

    /// <summary>The secret in the request's Authorization header, or null when it carries none.</summary>
    public static string? TokenOf(HttpRequest request)
    {
        var header = request.Headers.Authorization.ToString();
        return header.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase) ? header[Prefix.Length..].Trim() : null;
    }
}

/// <summary>Authenticates a request by the device token in its <c>Authorization</c> header.</summary>
public sealed class DeviceTokenAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder,
    IConfiguration configuration,
    TimeProvider time) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!AccountDefaults.IsEnabled(configuration) || DeviceTokenDefaults.TokenOf(Request) is not { } secret)
            return AuthenticateResult.NoResult();

        var db = Context.RequestServices.GetRequiredService<TaskDbContext>();
        var users = Context.RequestServices.GetRequiredService<UserManager<AppUser>>();
        var hash = DeviceTokenDefaults.Hash(secret);
        var token = await db.DeviceTokens.AsNoTracking().SingleOrDefaultAsync(t => t.TokenHash == hash, Context.RequestAborted);
        var now = time.GetLocalNow().DateTime;

        if (token is null
            || now - token.LastUsedAt > DeviceTokenDefaults.Unused
            || await users.FindByIdAsync(token.UserId) is not { } account
            || AccountStatus.IsDisabled(account)
            || account.SecurityStamp != token.SecurityStamp)
            return AuthenticateResult.Fail("This sign-in has ended.");

        // At most once a day: a write on every request would buy nothing.
        if (now - token.LastUsedAt >= TimeSpan.FromDays(1))
            await db.DeviceTokens.Where(t => t.Id == token.Id)
                .ExecuteUpdateAsync(set => set.SetProperty(t => t.LastUsedAt, now), Context.RequestAborted);

        var identity = new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, account.Id), new Claim(AccountDefaults.AccountIdClaim, account.Id)],
            DeviceTokenDefaults.Scheme);
        return AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), DeviceTokenDefaults.Scheme));
    }

    // Status only, as for the cookie: the API-key scheme, last in the policies, writes the one problem body.
    protected override Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        Response.StatusCode = StatusCodes.Status401Unauthorized;
        return Task.CompletedTask;
    }
}

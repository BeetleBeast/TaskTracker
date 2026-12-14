using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using TaskTracker.Api.Hardening;

namespace TaskTracker.Api.Infrastructure;

/// <summary>Whose list is being read and written.</summary>
public interface ICurrentUser
{
    /// <summary>The account this request works for, or null when there is none.</summary>
    string? Id { get; }

    /// <summary>
    /// Whether only <see cref="Id"/>'s rows may be seen: true for a request with accounts on. With no id it then
    /// sees nothing. False for accounts off and for work outside a request (tools, startup).
    /// </summary>
    bool Restricted { get; }

    /// <summary>Works for this account from here on: for a request whose credential names no principal (the feed).</summary>
    void ActAs(string? ownerId);
}

/// <summary>Nobody: what repositories use when they are built without a current user (tests, tools).</summary>
public sealed class NoCurrentUser : ICurrentUser
{
    public static readonly NoCurrentUser Instance = new();

    private NoCurrentUser() { }

    public string? Id => null;

    public bool Restricted => false;

    public void ActAs(string? ownerId) { }
}

/// <summary>
/// The account of the current request. An API-key principal has an id of its own (<c>api-key-n</c>) that is no row in
/// AspNetUsers, so a name identifier only counts from the Identity cookie; other credentials name their account in the
/// <see cref="AccountDefaults.AccountIdClaim"/> claim.
/// </summary>
public sealed class HttpCurrentUser(IHttpContextAccessor accessor, IConfiguration configuration) : ICurrentUser
{
    private readonly bool accountsOn = AccountDefaults.IsEnabled(configuration);
    private string? actingAs;

    public bool Restricted => accountsOn && accessor.HttpContext is not null;

    public string? Id
    {
        get
        {
            if (actingAs is not null) return actingAs;
            if (accessor.HttpContext?.User is not { } user) return null;

            var signedIn = user.Identities
                .FirstOrDefault(i => i.IsAuthenticated && i.AuthenticationType == IdentityConstants.ApplicationScheme);
            return signedIn?.FindFirst(ClaimTypes.NameIdentifier)?.Value
                ?? user.Identities.Where(i => i.IsAuthenticated)
                    .Select(i => i.FindFirst(AccountDefaults.AccountIdClaim)?.Value)
                    .FirstOrDefault(id => id is not null);
        }
    }

    public void ActAs(string? ownerId) => actingAs = ownerId;
}

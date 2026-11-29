using System.Security.Claims;
using Microsoft.AspNetCore.Identity;

namespace TaskTracker.Api.Infrastructure;

/// <summary>Who is making the request, so new rows can record their owner.</summary>
public interface ICurrentUser
{
    /// <summary>The signed-in account's id, or null when there is none (accounts off, or an API key).</summary>
    string? Id { get; }
}

/// <summary>Nobody: what repositories use when they are built without a current user (tests, tools).</summary>
public sealed class NoCurrentUser : ICurrentUser
{
    public static readonly NoCurrentUser Instance = new();

    private NoCurrentUser() { }

    public string? Id => null;
}

/// <summary>
/// The account signed in with the session cookie. An API-key principal has an id of its own (<c>api-key-n</c>) that
/// is no row in AspNetUsers, so only an identity authenticated by the Identity cookie scheme counts.
/// </summary>
public sealed class HttpCurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    public string? Id =>
        accessor.HttpContext?.User.Identities
            .FirstOrDefault(i => i.IsAuthenticated && i.AuthenticationType == IdentityConstants.ApplicationScheme)
            ?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
}

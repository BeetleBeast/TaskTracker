using Microsoft.AspNetCore.Identity;

namespace TaskTracker.Api.Model;

/// <summary>A person who can sign in to the browser app. Created with the <c>create-user</c> command.</summary>
public class AppUser : IdentityUser
{
    /// <summary>
    /// The username: how people find and see each other when sharing. Optional, unique ignoring case. Identity's
    /// own <c>UserName</c> stays the email, which is what sign-in looks up.
    /// </summary>
    public string? Handle { get; set; }
}

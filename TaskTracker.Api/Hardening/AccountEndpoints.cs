using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using TaskTracker.Api.Data;
using TaskTracker.Api.Model;

namespace TaskTracker.Api.Hardening;

/// <summary>Sign-in endpoints under <see cref="AccountDefaults.Prefix"/>, mapped only when accounts are on.</summary>
public static class AccountEndpoints
{
    /// <summary>Identity's endpoints that stay reachable; every other one it maps answers 404.</summary>
    private static readonly string[] Reachable = ["/login", "/manage/info"];

    private const long MaxBodyBytes = 4 * 1024;

    /// <summary>
    /// Maps <c>POST login?useCookies=true</c>, <c>GET</c>/<c>POST manage/info</c> (Identity's), <c>POST logout</c> and
    /// <c>POST</c>/<c>DELETE device</c>,
    /// all behind a 4 KB body limit; <c>login</c> also has the <see cref="AccountDefaults.LoginRateLimitPolicy"/> throttle.
    /// Does nothing when accounts are off. Call after <c>MapControllers()</c> and before <c>UseWebAppFallback()</c>.
    /// </summary>
    public static WebApplication MapAccountApi(this WebApplication app)
    {
        if (!AccountDefaults.IsEnabled(app.Configuration)) return app;

        var account = app.MapGroup(AccountDefaults.Prefix)
            .WithMetadata(new RequestSizeLimitAttribute(MaxBodyBytes)); // the server stops reading past 4 KB
        // And a declared length over 4 KB is refused before the body is read at all (also where the server
        // does not apply the limit, such as the test server).
        ((IEndpointConventionBuilder)account).Finally(endpoint =>
        {
            var handler = endpoint.RequestDelegate!;
            endpoint.RequestDelegate = context =>
            {
                if (context.Request.ContentLength > MaxBodyBytes)
                {
                    context.Response.StatusCode = StatusCodes.Status413PayloadTooLarge;
                    return Task.CompletedTask;
                }
                return handler(context);
            };
        });

        account.MapIdentityApi<AppUser>().Add(endpoint =>
        {
            var path = (endpoint as RouteEndpointBuilder)?.RoutePattern.RawText ?? "";
            if (path.EndsWith("/login", StringComparison.OrdinalIgnoreCase))
            {
                // Only login is throttled: manage/info is called freely by a signed-in browser.
                endpoint.Metadata.Add(new EnableRateLimitingAttribute(AccountDefaults.LoginRateLimitPolicy));
                endpoint.FilterFactories.Add((_, next) => context => RequireCookies(context, next));
                endpoint.FilterFactories.Add((_, next) => context => RefuseWaiting(context, next));
            }
            if (path.EndsWith("/manage/info", StringComparison.OrdinalIgnoreCase))
                endpoint.FilterFactories.Add((_, next) => context => KeepSignedIn(context, next));
            if (Reachable.Any(reachable => path.EndsWith(reachable, StringComparison.OrdinalIgnoreCase)))
                return;

            // Registration, refresh tokens, email flows and 2FA are not offered. Replacing the handler (rather than
            // filtering it) answers 404 before any body binding or authorization, for anyone.
            endpoint.Metadata.Add(new AllowAnonymousAttribute());
            endpoint.RequestDelegate = context =>
            {
                context.Response.StatusCode = StatusCodes.Status404NotFound;
                return Task.CompletedTask;
            };
        });

        MapDeviceSignIn(account);
        account.MapSignUp();
        account.MapSignUpRequests();

        account.MapPost("/logout", async (HttpContext context) =>
        {
            await context.SignOutAsync(IdentityConstants.ApplicationScheme);
            return Results.NoContent();
        });
        return app;
    }

    private sealed record DeviceSignIn(string? Email, string? Password);

    private sealed record DeviceSignedIn(string Token, string Email);

    /// <summary><c>POST device</c> signs a phone in and <c>DELETE device</c> signs that one out.</summary>
    private static void MapDeviceSignIn(RouteGroupBuilder account)
    {
        account.MapPost("/device", async (
                DeviceSignIn request, UserManager<AppUser> users, SignInManager<AppUser> signIn, TaskDbContext db, TimeProvider time) =>
            {
                if (request.Email is { } asked && request.Password is { } given && await IsWaitingAsync(users, asked, given))
                    return WaitingForApproval();
                if (request.Email is not { } email || request.Password is not { } password
                    || await users.FindByEmailAsync(email) is not { } user
                    || !(await signIn.CheckPasswordSignInAsync(user, password, lockoutOnFailure: true)).Succeeded)
                    return Results.Problem(title: "Unauthorized", detail: Messages.WrongEmailOrPassword,
                        statusCode: StatusCodes.Status401Unauthorized);

                var token = DeviceTokenDefaults.NewToken();
                var now = time.GetLocalNow().DateTime;
                db.DeviceTokens.Add(new DeviceToken
                {
                    UserId = user.Id,
                    TokenHash = DeviceTokenDefaults.Hash(token),
                    SecurityStamp = await users.GetSecurityStampAsync(user),
                    CreatedAt = now,
                    LastUsedAt = now,
                });
                await db.SaveChangesAsync();
                return Results.Ok(new DeviceSignedIn(token, user.Email!));
            })
            .AllowAnonymous()
            .RequireRateLimiting(AccountDefaults.LoginRateLimitPolicy);

        var onlyDeviceTokens = new AuthorizationPolicyBuilder(DeviceTokenDefaults.Scheme).RequireAuthenticatedUser().Build();
        account.MapDelete("/device", async (HttpContext context, TaskDbContext db) =>
            {
                var hash = DeviceTokenDefaults.Hash(DeviceTokenDefaults.TokenOf(context.Request)!);
                await db.DeviceTokens.Where(t => t.TokenHash == hash).ExecuteDeleteAsync(context.RequestAborted);
                return Results.NoContent();
            })
            .RequireAuthorization(onlyDeviceTokens);
    }

    // Said only to someone who has the password; anyone else gets the usual refusal.
    private static async Task<bool> IsWaitingAsync(UserManager<AppUser> users, string email, string password) =>
        await users.FindByEmailAsync(email) is { } user
        && AccountStatus.IsWaiting(user)
        && await users.CheckPasswordAsync(user, password);

    private static IResult WaitingForApproval() => Results.Problem(
        title: "Waiting for approval", detail: Messages.WaitingForApproval, statusCode: StatusCodes.Status403Forbidden);

    private static async ValueTask<object?> RefuseWaiting(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var users = context.HttpContext.RequestServices.GetRequiredService<UserManager<AppUser>>();
        if (context.Arguments.OfType<LoginRequest>().FirstOrDefault() is { Email: { } email, Password: { } password }
            && await IsWaitingAsync(users, email, password))
            return WaitingForApproval();
        return await next(context);
    }

    /// <summary>
    /// A changed password ends every session, so the browser that changed it gets a new cookie.
    /// </summary>
    private static async ValueTask<object?> KeepSignedIn(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var result = await next(context);
        var http = context.HttpContext;
        if (HttpMethods.IsPost(http.Request.Method)
            && (result is INestedHttpResult nested ? nested.Result : result) is IStatusCodeHttpResult { StatusCode: StatusCodes.Status200OK }
            && http.User.Identities.Any(i => i.AuthenticationType == IdentityConstants.ApplicationScheme))
        {
            var signIn = http.RequestServices.GetRequiredService<SignInManager<AppUser>>();
            if (await signIn.UserManager.GetUserAsync(http.User) is { } user)
                await signIn.RefreshSignInAsync(user);
        }
        return result;
    }

    /// <summary>
    /// Login only issues the session cookie: Identity's bearer tokens are not registered, so without
    /// <c>useCookies=true</c> its sign-in would fail with a 500.
    /// </summary>
    private static ValueTask<object?> RequireCookies(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        if (!(bool.TryParse(context.HttpContext.Request.Query["useCookies"], out var cookies) && cookies))
            return ValueTask.FromResult<object?>(Results.Problem(
                title: "Bad request",
                detail: Messages.SignInWithCookies,
                statusCode: StatusCodes.Status400BadRequest));
        return next(context);
    }
}

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using TaskTracker.Api.Model;

namespace TaskTracker.Api.Hardening;

/// <summary>Sign-in endpoints under <see cref="AccountDefaults.Prefix"/>, mapped only when accounts are on.</summary>
public static class AccountEndpoints
{
    /// <summary>Identity's endpoints that stay reachable; every other one it maps answers 404.</summary>
    private static readonly string[] Reachable = ["/login", "/manage/info"];

    private const long MaxBodyBytes = 4 * 1024;

    /// <summary>
    /// Maps <c>POST login?useCookies=true</c>, <c>GET</c>/<c>POST manage/info</c> (Identity's) and <c>POST logout</c>,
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
            }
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

        account.MapPost("/logout", async (HttpContext context) =>
        {
            await context.SignOutAsync(IdentityConstants.ApplicationScheme);
            return Results.NoContent();
        });
        return app;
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
                detail: "Sign in with useCookies=true.",
                statusCode: StatusCodes.Status400BadRequest));
        return next(context);
    }
}

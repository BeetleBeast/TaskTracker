using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi.Models;

namespace TaskTracker.Api.Hardening;

public static class ApiKeyDefaults
{
    public const string Scheme = "ApiKey";
    public const string HeaderName = "X-Api-Key";
    public const string ConfigKey = "Auth:ApiKeys";

    /// <summary>Paths that stay reachable without a key or session even when authentication is on.</summary>
    public static readonly string[] AnonymousPaths = ["/health", "/openapi"];

    /// <summary>Also reachable without a key or session, but only when sign-in accounts are on.</summary>
    public static readonly string[] AccountAnonymousPaths =
        [AccountDefaults.Prefix + "/login", AccountDefaults.Prefix + "/logout"];
}

/// <summary>
/// The configured API keys, kept only as SHA-256 hashes. A key is checked by hashing the candidate and comparing
/// it against every stored hash in fixed time, so neither the key's length nor where it differs leaks through timing.
/// </summary>
public sealed class ApiKeyStore
{
    private readonly byte[][] _hashes;

    public ApiKeyStore(IConfiguration configuration)
    {
        _hashes = ConfigList.Read(configuration, ApiKeyDefaults.ConfigKey)
            .Select(key => SHA256.HashData(Encoding.UTF8.GetBytes(key)))
            .ToArray();
    }

    /// <summary>True when at least one key is configured. Otherwise the API is open.</summary>
    public bool Enabled => _hashes.Length > 0;

    public int Count => _hashes.Length;

    /// <summary>The index of the matching key, or -1. Always compares against every key.</summary>
    public int Match(string? candidate)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(candidate ?? ""));
        var found = -1;
        for (var i = 0; i < _hashes.Length; i++)
            if (CryptographicOperations.FixedTimeEquals(hash, _hashes[i]) && found < 0)
                found = i;
        return found;
    }
}

/// <summary>Authenticates a request by its <c>X-Api-Key</c> header.</summary>
public sealed class ApiKeyAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder,
    ApiKeyStore keys,
    IConfiguration configuration) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!keys.Enabled || !Request.Headers.TryGetValue(ApiKeyDefaults.HeaderName, out var header))
            return Task.FromResult(AuthenticateResult.NoResult());

        var index = keys.Match(header.ToString());
        if (index < 0)
            return Task.FromResult(AuthenticateResult.Fail("Invalid API key."));

        var identity = new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, $"api-key-{index}")],
            ApiKeyDefaults.Scheme);
        return Task.FromResult(AuthenticateResult.Success(
            new AuthenticationTicket(new ClaimsPrincipal(identity), ApiKeyDefaults.Scheme)));
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        Response.Headers.WWWAuthenticate = ApiKeyDefaults.Scheme;
        return Results.Problem(
                title: "Unauthorized",
                detail: AccountDefaults.IsEnabled(configuration)
                    ? $"Sign in, or send a valid API key in the {ApiKeyDefaults.HeaderName} header."
                    : $"A valid API key is required in the {ApiKeyDefaults.HeaderName} header.",
                statusCode: StatusCodes.Status401Unauthorized)
            .ExecuteAsync(Context);
    }

    protected override Task HandleForbiddenAsync(AuthenticationProperties properties) =>
        Results.Problem(title: "Forbidden", statusCode: StatusCodes.Status403Forbidden).ExecuteAsync(Context);
}

/// <summary>Satisfied by an authenticated caller (API key or session cookie), or by a request to one of the always-open paths.</summary>
public sealed class ApiKeyRequirement : IAuthorizationRequirement;

public sealed class ApiKeyAuthorizationHandler(IConfiguration configuration) : AuthorizationHandler<ApiKeyRequirement>
{
    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, ApiKeyRequirement requirement)
    {
        if (context.User.Identity?.IsAuthenticated == true
            || (context.Resource is HttpContext http && IsAnonymousPath(http.Request.Path)))
            context.Succeed(requirement);

        return Task.CompletedTask;
    }

    private bool IsAnonymousPath(PathString path) =>
        ApiKeyDefaults.AnonymousPaths.Any(open => path.StartsWithSegments(open, StringComparison.OrdinalIgnoreCase))
        || (AccountDefaults.IsEnabled(configuration)
            && ApiKeyDefaults.AccountAnonymousPaths.Any(open => path.StartsWithSegments(open, StringComparison.OrdinalIgnoreCase)));
}

internal static class ApiKeyExtensions
{
    public static IServiceCollection AddApiKeyAuth(this IServiceCollection services)
    {
        services.AddSingleton<ApiKeyStore>();
        services.AddSingleton<IAuthorizationHandler, ApiKeyAuthorizationHandler>();

        services.AddAuthentication(ApiKeyDefaults.Scheme)
            .AddScheme<AuthenticationSchemeOptions, ApiKeyAuthenticationHandler>(ApiKeyDefaults.Scheme, null);

        // Read lazily, so the keys and the accounts switch come from the final configuration (including test overrides).
        services.AddOptions<AuthorizationOptions>().Configure<ApiKeyStore, IConfiguration>((authorization, store, configuration) =>
        {
            var accounts = AccountDefaults.IsEnabled(configuration);
            if (!store.Enabled && !accounts) return; // no keys and no accounts: the API stays open

            // A session cookie or an API key. The cookie comes first, so on a challenge it only sets the status
            // and the API-key handler, last, writes the single problem+json body.
            string[] schemes = accounts ? [IdentityConstants.ApplicationScheme, ApiKeyDefaults.Scheme] : [ApiKeyDefaults.Scheme];

            // Everything needs a caller unless it opts out, so a newly added endpoint is protected by default.
            authorization.FallbackPolicy = new AuthorizationPolicyBuilder(schemes)
                .AddRequirements(new ApiKeyRequirement())
                .Build();
            if (accounts)
                authorization.DefaultPolicy = new AuthorizationPolicyBuilder(schemes)
                    .RequireAuthenticatedUser()
                    .Build();
        });

        // Describe the scheme in the OpenAPI document (and so in Swagger UI's "Authorize" button).
        services.Configure<OpenApiOptions>("v1", openApi =>
            openApi.AddDocumentTransformer((document, context, _) =>
            {
                if (!context.ApplicationServices.GetRequiredService<ApiKeyStore>().Enabled)
                    return Task.CompletedTask;

                document.Components ??= new OpenApiComponents();
                document.Components.SecuritySchemes[ApiKeyDefaults.Scheme] = new OpenApiSecurityScheme
                {
                    Type = SecuritySchemeType.ApiKey,
                    In = ParameterLocation.Header,
                    Name = ApiKeyDefaults.HeaderName,
                    Description = "API key from the server's Auth:ApiKeys setting.",
                };
                document.SecurityRequirements.Add(new OpenApiSecurityRequirement
                {
                    [new OpenApiSecurityScheme
                    {
                        Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = ApiKeyDefaults.Scheme },
                    }] = [],
                });
                return Task.CompletedTask;
            }));

        return services;
    }
}

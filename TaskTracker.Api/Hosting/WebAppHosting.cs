namespace TaskTracker.Api.Hosting;

/// <summary>
/// Serves the browser app (a single-page app built into the web root) next to the API. With no
/// <c>index.html</c> in the web root nothing changes: every non-API path is a plain 404.
/// </summary>
public static class WebAppHosting
{
    private static readonly string[] ApiPrefixes = ["/api", "/health", "/openapi", "/swagger"];

    /// <summary>Serves <c>index.html</c> at <c>/</c> and the files next to it. Call before <c>UseApiHardening()</c>, so they need no key.</summary>
    public static WebApplication UseWebAppFiles(this WebApplication app)
    {
        app.UseDefaultFiles();
        // The shell must never be cached, or a new release would not show up. Its assets have hashed names.
        app.UseStaticFiles(new StaticFileOptions
        {
            OnPrepareResponse = context =>
            {
                if (context.File.Name.Equals("index.html", StringComparison.OrdinalIgnoreCase))
                    context.Context.Response.Headers.CacheControl = "no-cache";
            },
        });
        return app;
    }

    /// <summary>
    /// Answers any GET or HEAD that no endpoint handles with the app shell, so a deep link such as <c>/tasks/42</c>
    /// loads the app. Unknown API paths and missing files pass through untouched (404 problem+json, or 401 when
    /// authentication is on). Call after <c>UseApiHardening()</c> and before <c>UseAuthorization()</c>.
    /// </summary>
    /// <remarks>
    /// This is a middleware, not a catch-all route: a catch-all route would match every GET and so turn the
    /// API's "405 Method Not Allowed" for a known path into a 404. Routing runs at the start of the pipeline, so
    /// the endpoint is already known here. It must run before authorization: a request without an endpoint
    /// falls under the fallback policy, which would otherwise answer a deep link with 401 when keys or accounts
    /// are on. Requests that match an endpoint (and every API path) pass on to authorization unchanged.
    /// </remarks>
    public static WebApplication UseWebAppFallback(this WebApplication app)
    {
        app.Use(async (context, next) =>
        {
            var path = context.Request.Path.Value ?? "/";
            var shell = app.Environment.WebRootFileProvider.GetFileInfo("index.html");
            if (context.GetEndpoint() is not null
                || !(HttpMethods.IsGet(context.Request.Method) || HttpMethods.IsHead(context.Request.Method))
                || IsApiPath(path) || LastSegmentHasExtension(path) || !shell.Exists)
            {
                await next(context);
                return;
            }

            context.Response.ContentType = "text/html; charset=utf-8";
            context.Response.Headers.CacheControl = "no-cache";
            await context.Response.SendFileAsync(shell);
        });
        return app;
    }

    private static bool IsApiPath(string path) =>
        ApiPrefixes.Any(prefix => path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
            && (path.Length == prefix.Length || path[prefix.Length] == '/'));

    private static bool LastSegmentHasExtension(string path) =>
        path[(path.LastIndexOf('/') + 1)..].Contains('.');
}

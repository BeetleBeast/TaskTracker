using Microsoft.AspNetCore.Http.Features;

namespace TaskTracker.Api.Infrastructure;

/// <summary><c>GET /api/events</c>, the stream an open app listens on, and the signal that feeds it.</summary>
public static class LiveUpdateEndpoints
{
    // Often enough that a silent connection is taken for a dead one.
    private static readonly TimeSpan Heartbeat = TimeSpan.FromSeconds(25);
    // The app then connects again, and so signs in again.
    private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(10);

    public static IServiceCollection AddLiveUpdates(this IServiceCollection services)
    {
        services.AddSingleton<LiveUpdates>();
        services.AddHostedService(provider => provider.GetRequiredService<LiveUpdates>());
        return services;
    }

    /// <summary>After every request that may have written something. Call before <c>MapControllers()</c>.</summary>
    public static IApplicationBuilder UseLiveUpdateSignal(this IApplicationBuilder app) => app.Use(async (context, next) =>
    {
        await next(context);
        var method = context.Request.Method;
        if (!HttpMethods.IsGet(method) && !HttpMethods.IsHead(method) && !HttpMethods.IsOptions(method)
            && context.Response.StatusCode < StatusCodes.Status400BadRequest)
            context.RequestServices.GetRequiredService<LiveUpdates>().Changed(ClientOf(context));
    });

    private static string? ClientOf(HttpContext context) =>
        context.Request.Headers[LiveUpdates.ClientHeader].ToString() is { Length: > 0 and <= 64 } id ? id : null;

    public static WebApplication MapLiveUpdates(this WebApplication app)
    {
        // Not in the API description: it is a stream for the app itself, holding nothing but "changed".
        app.MapGet("/api/events", ListenAsync).ExcludeFromDescription();
        return app;
    }

    private static async Task ListenAsync(HttpContext context, ICurrentUser user, LiveUpdates live, IHostApplicationLifetime host)
    {
        using var ending = CancellationTokenSource.CreateLinkedTokenSource(context.RequestAborted, host.ApplicationStopping);
        ending.CancelAfter(Lifetime);

        LiveUpdates.Listener? listener = null;
        try
        {
            listener = await live.ListenAsync(user, ClientOf(context), ending.Token);
            context.Response.ContentType = "text/event-stream";
            context.Response.Headers.CacheControl = "no-store";
            context.Features.Get<IHttpResponseBodyFeature>()?.DisableBuffering();
            await SendAsync(context, ": listening\n\n", ending.Token);

            while (true)
            {
                using var beat = CancellationTokenSource.CreateLinkedTokenSource(ending.Token);
                beat.CancelAfter(Heartbeat);
                try
                {
                    if (!await listener.Signals.WaitToReadAsync(beat.Token)) return;
                }
                catch (OperationCanceledException) when (!ending.IsCancellationRequested)
                {
                    await SendAsync(context, ":\n\n", ending.Token);
                    continue;
                }
                listener.Signals.TryRead(out _);
                await SendAsync(context, "data: changed\n\n", ending.Token);
            }
        }
        catch (OperationCanceledException) when (ending.IsCancellationRequested)
        {
            // The app went away, the server is stopping, or the stream is old enough.
        }
        finally
        {
            if (listener is not null) await live.ForgetAsync(listener);
        }
    }

    private static async Task SendAsync(HttpContext context, string text, CancellationToken ct)
    {
        await context.Response.WriteAsync(text, ct);
        await context.Response.Body.FlushAsync(ct);
    }
}

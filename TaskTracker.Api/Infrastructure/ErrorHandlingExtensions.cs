using System.Diagnostics;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.Options;

namespace TaskTracker.Api.Infrastructure;

/// <summary>
/// One error format for the whole API: RFC 7807 <c>application/problem+json</c>. The controllers already
/// answer 400/404/409 that way; this adds the cases they cannot cover, namely an unhandled exception (500)
/// and the framework's own empty 404/405/415 responses.
/// </summary>
public static class ErrorHandlingExtensions
{
    public static IServiceCollection AddApiErrorHandling(this IServiceCollection services)
    {
        services.AddProblemDetails();
        services.AddOptions<ProblemDetailsOptions>().Configure<IHostEnvironment>((options, env) =>
            options.CustomizeProblemDetails = context =>
            {
                var problem = context.ProblemDetails;

                // Same id the controllers' own error responses carry, so a client can quote it and
                // it can be found in the logs.
                problem.Extensions["traceId"] = Activity.Current?.Id ?? context.HttpContext.TraceIdentifier;

                // The exception itself (message, stack trace) only ever goes to a developer's screen.
                // Anywhere else the response says only that something went wrong.
                if (env.IsDevelopment() && context.HttpContext.Features.Get<IExceptionHandlerFeature>()?.Error is { } error)
                    problem.Detail = error.ToString();
            });

        return services;
    }

    public static IApplicationBuilder UseApiErrorHandling(this IApplicationBuilder app)
    {
        // Unhandled exception -> 500 problem+json (and the exception is logged by the middleware). A bad request
        // (unreadable or too large body), which minimal APIs throw in Development, keeps its own 400/413.
        app.UseExceptionHandler(new ExceptionHandlerOptions
        {
            StatusCodeSelector = exception => exception is BadHttpRequestException bad
                ? bad.StatusCode
                : StatusCodes.Status500InternalServerError,
        });
        // Empty 4xx/5xx responses from the framework (unknown route, wrong method, unsupported
        // content type) -> problem+json. Responses that already have a body are left alone.
        app.UseStatusCodePages();
        return app;
    }
}

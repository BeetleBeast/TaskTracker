using System.Globalization;
using Microsoft.Net.Http.Headers;

namespace TaskTracker.Api.Localization;

/// <summary>
/// The language a request is answered in: the best of English, Dutch and French in its Accept-Language header,
/// else English. Only the UI culture is set, so dates and numbers are read and written as before.
/// </summary>
public static class RequestLanguage
{
    private static readonly string[] Languages = ["en", "nl", "fr"];

    /// <summary>"en", "nl" or "fr" for this Accept-Language header.</summary>
    public static string Of(string? acceptLanguage)
    {
        if (!StringWithQualityHeaderValue.TryParseList([acceptLanguage ?? ""], out var asked))
            return Languages[0];

        return asked
            .Where(each => each.Quality is not 0)
            .OrderByDescending(each => each.Quality ?? 1) // a stable sort: among equals the first one asked for wins
            .Select(each => each.Value.ToString().Split('-')[0].ToLowerInvariant())
            .FirstOrDefault(Languages.Contains) ?? Languages[0];
    }

    /// <summary>Words the answers to each request in its language.</summary>
    public static IApplicationBuilder UseRequestLanguage(this IApplicationBuilder app) => app.Use((context, next) =>
    {
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(Of(context.Request.Headers.AcceptLanguage));
        return next(context);
    });
}

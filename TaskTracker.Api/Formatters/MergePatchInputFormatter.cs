using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Formatters;
using Microsoft.Extensions.Options;
using TaskTracker.Api.Dtos;

namespace TaskTracker.Api.Formatters;

/// <summary>
/// Reads JSON merge patch bodies (application/merge-patch+json, RFC 7396) into the patch DTOs,
/// with the app's normal JSON settings.
/// </summary>
/// <remarks>
/// The regular JSON formatter would read these bodies too (it accepts any application/*+json),
/// so this exists for the OpenAPI document: it is what makes PATCH list
/// application/merge-patch+json as a request type, and because it only reads patch types,
/// PUT and POST don't claim to accept merge patches.
/// </remarks>
public sealed class MergePatchInputFormatter : SystemTextJsonInputFormatter
{
    public const string MediaType = "application/merge-patch+json";

    public MergePatchInputFormatter(JsonOptions options, ILogger<SystemTextJsonInputFormatter> logger)
        : base(options, logger)
    {
        SupportedMediaTypes.Clear();
        SupportedMediaTypes.Add(MediaType);
    }

    protected override bool CanReadType(Type type) => type == typeof(TaskPatchRequest);

    /// <summary>Adds the formatter to MVC, ahead of the regular JSON formatter.</summary>
    public sealed class Setup(IOptions<JsonOptions> json, ILogger<SystemTextJsonInputFormatter> logger)
        : IConfigureOptions<MvcOptions>
    {
        public void Configure(MvcOptions options) =>
            options.InputFormatters.Insert(0, new MergePatchInputFormatter(json.Value, logger));
    }
}

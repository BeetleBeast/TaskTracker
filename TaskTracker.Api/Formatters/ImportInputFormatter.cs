using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Formatters;
using Microsoft.Extensions.Options;
using TaskTracker.Api.Dtos;

namespace TaskTracker.Api.Formatters;

/// <summary>
/// Reads the body of POST /api/tasks/import (<see cref="ImportRequest"/>), with the app's normal JSON settings but a
/// deeper nesting limit, so subtasks can nest <see cref="ImportRequest.MaxDepth"/> levels below a top-level task.
/// </summary>
/// <remarks>
/// MVC's JSON reading stops at a depth of 32, which a tree of subtasks reaches at about 14 levels (each level is an
/// object in an array). A body that is too deep or not valid JSON is a 400 here, as anywhere else; it is reported
/// under "$" when the place it went wrong is nested too deeply to be a ModelState key (MVC's own formatter answers a
/// 500 there).
/// </remarks>
public sealed class ImportInputFormatter : TextInputFormatter
{
    // Two levels per level of subtasks (the task object and its subtasks array), the three above the top-level
    // task ({ "tasks": [ { ...), and room for a deepest task's own links or notes.
    private const int JsonMaxDepth = 2 * ImportRequest.MaxDepth + 8;

    // MVC's limit on the depth of a ModelState key, which a JSON path at least as deep as this can't be.
    private const int DeepestKey = 30;

    private readonly JsonSerializerOptions options;

    public ImportInputFormatter(JsonOptions json)
    {
        options = new JsonSerializerOptions(json.JsonSerializerOptions) { MaxDepth = JsonMaxDepth };

        SupportedEncodings.Add(UTF8EncodingWithoutBOM);
        SupportedEncodings.Add(UTF16EncodingLittleEndian);
        SupportedMediaTypes.Add("application/json");
        SupportedMediaTypes.Add("text/json");
        SupportedMediaTypes.Add("application/*+json");
    }

    protected override bool CanReadType(Type type) => type == typeof(ImportRequest);

    public override async Task<InputFormatterResult> ReadRequestBodyAsync(InputFormatterContext context, Encoding encoding)
    {
        var body = context.HttpContext.Request.Body;
        var transcoding = encoding.CodePage == Encoding.UTF8.CodePage ? null : Encoding.CreateTranscodingStream(body, encoding, Encoding.UTF8, leaveOpen: true);
        try
        {
            var model = await JsonSerializer.DeserializeAsync(transcoding ?? body, context.ModelType, options, context.HttpContext.RequestAborted);
            return model is null ? await InputFormatterResult.NoValueAsync() : await InputFormatterResult.SuccessAsync(model);
        }
        catch (JsonException ex)
        {
            var key = ex.Path is { } path && path.Count(c => c is '.' or '[') < DeepestKey ? path : "$";
            context.ModelState.TryAddModelError(key, ex.Message);
            return await InputFormatterResult.FailureAsync();
        }
        finally
        {
            if (transcoding is not null)
                await transcoding.DisposeAsync();
        }
    }

    /// <summary>Adds the formatter to MVC, ahead of the regular JSON formatter.</summary>
    public sealed class Setup(IOptions<JsonOptions> json) : IConfigureOptions<MvcOptions>
    {
        public void Configure(MvcOptions options) => options.InputFormatters.Insert(0, new ImportInputFormatter(json.Value));
    }
}

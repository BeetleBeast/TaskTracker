using System.ComponentModel;
using System.Globalization;
using System.Reflection;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi.Models;
using TaskTracker.Api.Data;
using TaskTracker.Api.Formatters;
using TaskTracker.Api.Hardening;
using TaskTracker.Api.Hosting;
using TaskTracker.Api.Infrastructure;
using TaskTracker.Api.Repositories;
using TaskTracker.Api.Service;

// English unless a request asks for another language (see Localization/), also on a server set up in Dutch:
// the account commands and anything outside a request stay English.
CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.GetCultureInfo("en");

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

// Enums travel as names ("InProgress"), never as numbers. MVC (the controllers) and the OpenAPI
// generator read separate JSON settings, so both get the same rule: without the second one the
// OpenAPI document would describe enums as plain integers with no values.
builder.Services.AddControllers(options =>
    {
        options.Filters.Add<AccessResultFilter>();
        LocalizedValidation.Add(options);
    })
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false)));
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false)));
// PATCH bodies are JSON merge patches (application/merge-patch+json); see MergePatchInputFormatter.
builder.Services.AddTransient<IConfigureOptions<MvcOptions>, MergePatchInputFormatter.Setup>();
// POST /api/tasks/import bodies are trees of subtasks, deeper than MVC's JSON reader allows; see ImportInputFormatter.
builder.Services.AddTransient<IConfigureOptions<MvcOptions>, ImportInputFormatter.Setup>();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi(options =>
{
    // Enums get their type-wide [Description] and an explicit "string" type (the generator
    // leaves the type out for enums that travel as names).
    //
    // A property of enum type may carry its own [Description] too. The generator would pour that
    // into the shared enum schema, and OpenAPI 3.0 ignores anything written next to a $ref, so
    // such a field is wrapped as { allOf: [ enum ], description: field text }. The enum stays
    // shared (and described once), while the field keeps its own text.
    //
    // A nullable enum (e.g. status in a PATCH body) gets the same treatment; its shared schema
    // (NullableOfStatusType) keeps null among its values and is marked nullable.
    options.AddSchemaTransformer((schema, context, _) =>
    {
        var type = Nullable.GetUnderlyingType(context.JsonTypeInfo.Type) ?? context.JsonTypeInfo.Type;
        if (!type.IsEnum) return Task.CompletedTask;

        var fieldDescription = context.JsonPropertyInfo is null ? null : schema.Description;

        schema.Type ??= "string";
        if (type.GetCustomAttribute<DescriptionAttribute>() is { } description)
            schema.Description = description.Description;

        if (fieldDescription is not null)
        {
            var enumSchema = new OpenApiSchema
            {
                Type = schema.Type,
                Enum = schema.Enum,
                Description = schema.Description,
                Nullable = schema.Nullable,
                Annotations = schema.Annotations, // keeps the generator's marker, so this part becomes the shared $ref
            };
            schema.Type = null;
            schema.Enum = [];
            schema.Nullable = false;
            schema.Annotations = new Dictionary<string, object>();
            schema.AllOf = [enumSchema];
            schema.Description = fieldDescription;
        }
        return Task.CompletedTask;
    });
});

builder.Services.AddDbContext<TaskDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("TaskTracker")));

// Who is signed in, for stamping OwnerId on new rows (null for an API key or with accounts off).
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, HttpCurrentUser>();

builder.Services.AddScoped<ITaskRepository, TaskRepository>();
builder.Services.AddScoped<IGroupRepository, GroupRepository>();
builder.Services.AddScoped<INoteRepository, NoteRepository>();
builder.Services.AddScoped<IMilestoneRepository, MilestoneRepository>();
builder.Services.AddScoped<ICalendarRepository, CalendarRepository>();
builder.Services.AddScoped<TaskService>();
builder.Services.AddScoped<TaskNames>();
builder.Services.AddScoped<ITaskNames>(services => services.GetRequiredService<TaskNames>());
builder.Services.AddScoped<SharedAccess>();
builder.Services.AddScoped<SharingService>();
builder.Services.AddScoped<Handover>();
builder.Services.AddScoped<TaskWorkflow>();
builder.Services.AddScoped<GroupWorkflow>();
builder.Services.AddScoped<NoteWorkflow>();
builder.Services.AddScoped<MilestoneWorkflow>();

// "Something changed", sent to open apps; see Infrastructure/LiveUpdates.cs.
builder.Services.AddLiveUpdates();

// Error responses (RFC 7807) and health checks; see Infrastructure/.
builder.Services.AddApiErrorHandling();
builder.Services.AddApiHealthChecks();

// Auth, CORS, rate limiting, recurrence limits and the TimeProvider (Time:ZoneId): see Hardening/ and README "Deployment / security".
builder.Services.AddApiHardening();

var app = builder.Build();

// `create-user <email>` and the other account commands do their work and exit instead of serving.
if (args is [var command, ..] && AccountTool.IsCommand(command))
    return await AccountTool.RunAsync(args, Console.In, Console.Out, app.Services);

// Configure the HTTP request pipeline.

// First, so it also covers everything below it: unhandled exception -> 500, empty 404/405/415 -> problem+json.
app.UseApiErrorHandling();
// What follows words its refusals in the request's language (Accept-Language).
app.UseRequestLanguage();

// This must come before Swagger. Otherwise the Swagger page is served over http while the
// OpenAPI document it fetches is redirected to https, which the browser blocks as a
// cross-origin request ("NetworkError when attempting to fetch resource").
app.UseHttpsRedirection();

if (!app.Environment.IsDevelopment())
    app.UseHsts();

// The browser app's shell and files; before UseApiHardening, so the login screen loads without a key.
app.UseWebAppFiles();
// The phone app's update files (/app-update), also without a key: the app reads them before anything else.
app.UseAppUpdateFiles();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    // Interactive page to try endpoints: https://localhost:7025/swagger
    // (http://localhost:5167/swagger redirects there when the https profile is used)
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "TaskTracker API v1");
        options.RoutePrefix = "swagger";
    });
}

app.UseApiHardening();

// Before UseAuthorization: a deep link such as /tasks/42 matches no endpoint, so the fallback policy would
// challenge it (401) before the shell is served. Requests that match an endpoint pass straight through.
app.UseWebAppFallback();

app.UseAuthorization();

// What is shared with the caller, read once per request.
app.UseAccessScope();

app.UseLiveUpdateSignal();

app.MapControllers();
app.MapLiveUpdates(); // /api/events
app.MapApiHealthChecks(); // /health, /health/live
app.MapAccountApi(); // /api/account/login, logout, manage/info; only with Auth:Accounts:Enabled

app.Run();
return 0;

// Lets the integration tests start the app (WebApplicationFactory<Program>).
public partial class Program { }

using System.ComponentModel;
using System.Reflection;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using TaskTracker.Api.Data;
using TaskTracker.Api.Repositories;
using TaskTracker.Api.Service;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers()
    .AddJsonOptions(options =>
        // Enums travel as names ("InProgress"), never as numbers.
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false)));
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi(options =>
{
    // Show an enum's [Description] on its schema. (Descriptions placed on enum-typed properties
    // end up on the shared enum schema too, so enums are described once, on the type.)
    options.AddSchemaTransformer((schema, context, _) =>
    {
        var type = context.JsonTypeInfo.Type;
        if (type.IsEnum && type.GetCustomAttribute<DescriptionAttribute>() is { } description)
            schema.Description = description.Description;
        return Task.CompletedTask;
    });
});

builder.Services.AddDbContext<TaskDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("TaskTracker")));

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<ITaskRepository, TaskRepository>();
builder.Services.AddScoped<TaskService>();

var app = builder.Build();

// Configure the HTTP request pipeline.

// This must come before Swagger. Otherwise the Swagger page is served over http while the
// OpenAPI document it fetches is redirected to https, which the browser blocks as a
// cross-origin request ("NetworkError when attempting to fetch resource").
app.UseHttpsRedirection();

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

app.UseAuthorization();

app.MapControllers();

app.Run();

// Lets the integration tests start the app (WebApplicationFactory<Program>).
public partial class Program { }

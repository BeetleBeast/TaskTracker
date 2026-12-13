using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace TaskTracker.Tests;

/// <summary>
/// A controller that exists only in the test project: it fails the way a bug or a dead dependency would.
/// The app does not know about it; <see cref="OperabilityApiTests"/> adds it to the app it starts.
/// </summary>
[ApiController]
[Route("test/boom")]
public class BoomController : ControllerBase
{
    public const string Secret = "Server=prod-db;Password=hunter2";

    [HttpGet]
    public IActionResult Get() => throw new InvalidOperationException($"Boom: {Secret}");
}

/// <summary>Error responses and health checks, through real HTTP requests into the real app and a real SQL Server.</summary>
public class OperabilityApiTests : IClassFixture<ApiFixture>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly ApiFixture _api;

    public OperabilityApiTests(ApiFixture api) => _api = api;

    // ---- helpers -------------------------------------------------------------------

    // The same app (and database) as the other tests, in the given environment, with BoomController added.
    private WebApplicationFactory<Program> App(string environment, string? connectionString = null) =>
        _api.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment(environment);
            if (connectionString is not null) builder.UseSetting("ConnectionStrings:TaskTracker", connectionString);
            builder.ConfigureTestServices(services =>
                services.AddControllers().AddApplicationPart(typeof(BoomController).Assembly));
        });

    private static async Task<JsonElement> ReadProblem(HttpResponseMessage response, HttpStatusCode expected)
    {
        Assert.Equal(expected, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(Json);
        Assert.Equal((int)expected, problem.GetProperty("status").GetInt32());
        Assert.False(string.IsNullOrWhiteSpace(problem.GetProperty("traceId").GetString()));
        return problem;
    }

    // ---- unhandled exceptions ------------------------------------------------------

    [Fact]
    public async Task An_unhandled_exception_is_a_500_problem_without_internal_detail()
    {
        await using var app = App("Production");
        var response = await app.CreateClient().GetAsync("/test/boom");

        var problem = await ReadProblem(response, HttpStatusCode.InternalServerError);

        Assert.False(problem.TryGetProperty("detail", out _));
        var body = problem.GetRawText();
        Assert.DoesNotContain("Boom", body);
        Assert.DoesNotContain(BoomController.Secret, body);
        Assert.DoesNotContain("InvalidOperationException", body);
        Assert.DoesNotContain(" at ", body); // no stack trace
    }

    [Fact]
    public async Task In_development_the_500_problem_carries_the_exception_for_the_developer()
    {
        await using var app = App("Development");
        var response = await app.CreateClient().GetAsync("/test/boom");

        var problem = await ReadProblem(response, HttpStatusCode.InternalServerError);

        Assert.Contains("Boom", problem.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task Each_500_gets_its_own_trace_id()
    {
        await using var app = App("Production");
        var http = app.CreateClient();

        var first = await ReadProblem(await http.GetAsync("/test/boom"), HttpStatusCode.InternalServerError);
        var second = await ReadProblem(await http.GetAsync("/test/boom"), HttpStatusCode.InternalServerError);

        Assert.NotEqual(first.GetProperty("traceId").GetString(), second.GetProperty("traceId").GetString());
    }

    // ---- the framework's own error responses ---------------------------------------

    [Fact]
    public async Task An_unknown_route_is_a_404_problem()
    {
        var response = await _api.CreateClient().GetAsync("/api/nothing-here");

        await ReadProblem(response, HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task A_route_that_does_not_match_its_constraint_is_a_404_problem()
    {
        var response = await _api.CreateClient().GetAsync("/api/tasks/not-a-number");

        await ReadProblem(response, HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task A_method_the_route_does_not_allow_is_a_405_problem()
    {
        var response = await _api.CreateClient().DeleteAsync("/api/tasks");

        await ReadProblem(response, HttpStatusCode.MethodNotAllowed);
    }

    [Fact]
    public async Task An_unsupported_content_type_is_a_415_problem()
    {
        var response = await _api.CreateClient().PostAsync("/api/tasks",
            new StringContent("title=x", Encoding.UTF8, "text/plain"));

        await ReadProblem(response, HttpStatusCode.UnsupportedMediaType);
    }

    // ---- what the controllers already did stays as it was --------------------------

    [Fact]
    public async Task The_controllers_400_404_and_409_are_unchanged()
    {
        var http = _api.CreateClient();

        var invalid = await http.PostAsJsonAsync("/api/tasks", new { title = "" }, Json);
        var invalidProblem = await ReadProblem(invalid, HttpStatusCode.BadRequest);
        Assert.True(invalidProblem.GetProperty("errors").EnumerateObject().Any()); // still lists each problem by field

        var missing = await http.GetAsync("/api/tasks/987654");
        var missingProblem = await ReadProblem(missing, HttpStatusCode.NotFound);
        Assert.Equal("Not Found", missingProblem.GetProperty("title").GetString());

        var name = "g" + Guid.NewGuid().ToString("N")[..12];
        Assert.Equal(HttpStatusCode.Created, (await http.PostAsJsonAsync("/api/groups", new { name }, Json)).StatusCode);
        var conflict = await http.PostAsJsonAsync("/api/groups", new { name }, Json);
        await ReadProblem(conflict, HttpStatusCode.Conflict);
    }

    // ---- health --------------------------------------------------------------------

    [Fact]
    public async Task Live_answers_200_without_checking_the_database()
    {
        // A database that cannot be reached must not make the process look dead.
        await using var app = App("Production", TestSqlServer.ConnectionString($"TaskTracker_Missing_{Guid.NewGuid():N}") + ";Connect Timeout=5");

        var response = await app.CreateClient().GetAsync("/health/live");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var report = await response.Content.ReadFromJsonAsync<JsonElement>(Json);
        Assert.Equal("Healthy", report.GetProperty("status").GetString());
        Assert.Equal(0, report.GetProperty("checks").GetArrayLength());
    }

    [Fact]
    public async Task Health_is_200_when_the_database_answers()
    {
        var response = await _api.CreateClient().GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
        var report = await response.Content.ReadFromJsonAsync<JsonElement>(Json);
        Assert.Equal("Healthy", report.GetProperty("status").GetString());
        var checks = report.GetProperty("checks").EnumerateArray().ToList();
        Assert.Equal(["database", "schema"], checks.Select(c => c.GetProperty("name").GetString()));
        Assert.All(checks, c => Assert.Equal("Healthy", c.GetProperty("status").GetString()));
    }

    [Fact]
    public async Task Health_is_503_and_reveals_nothing_when_the_database_cannot_be_reached()
    {
        var database = $"TaskTracker_Missing_{Guid.NewGuid():N}";
        await using var app = App("Development", TestSqlServer.ConnectionString(database) + ";Connect Timeout=5");

        var response = await app.CreateClient().GetAsync("/health");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        var report = JsonSerializer.Deserialize<JsonElement>(body, Json);
        Assert.Equal("Unhealthy", report.GetProperty("status").GetString());
        Assert.Equal("Unhealthy", report.GetProperty("checks")[0].GetProperty("status").GetString());

        // Not even in Development: no connection string, database name or exception text.
        Assert.DoesNotContain(database, body);
        Assert.DoesNotContain("Exception", body);
        Assert.DoesNotContain("Trusted_Connection", body);
    }

    [Fact]
    public async Task Health_responses_are_not_cached()
    {
        var response = await _api.CreateClient().GetAsync("/health");

        Assert.Contains("no-store", response.Headers.CacheControl?.ToString());
    }
}

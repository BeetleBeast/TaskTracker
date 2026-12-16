using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using TaskTracker.Api.Localization;

namespace TaskTracker.Tests;

/// <summary>
/// The language of the answers: a request that asks for Dutch or French in Accept-Language gets its refusals in it,
/// anything else gets English. Problem titles stay English. Real HTTP requests into the real app.
/// </summary>
public class LanguageApiTests(ApiFixture api) : IClassFixture<ApiFixture>
{
    private readonly HttpClient _http = api.CreateClient();

    [Theory]
    [InlineData("nl", "nl")]
    [InlineData("nl-BE,nl;q=0.9,en;q=0.8", "nl")]
    [InlineData("en;q=0.5,fr;q=0.9", "fr")]
    [InlineData("FR-ca", "fr")]
    [InlineData("de, nl;q=0.5", "nl")]
    [InlineData("nl;q=0, fr;q=0.1", "fr")]
    [InlineData("de", "en")]
    [InlineData("*", "en")]
    [InlineData("%%%", "en")]
    [InlineData("", "en")]
    [InlineData(null, "en")]
    public void The_language_is_the_best_one_asked_for_that_there_is(string? header, string expected) =>
        Assert.Equal(expected, RequestLanguage.Of(header));

    private async Task<(HttpStatusCode Status, JsonElement Body)> SendAsync(HttpMethod method, string path, string? body, string? language)
    {
        using var request = new HttpRequestMessage(method, path);
        if (body is not null)
            request.Content = new StringContent(body, Encoding.UTF8, method == HttpMethod.Patch ? "application/merge-patch+json" : "application/json");
        if (language is not null) request.Headers.TryAddWithoutValidation("Accept-Language", language);
        using var response = await _http.SendAsync(request);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return (response.StatusCode, json.RootElement.Clone());
    }

    private static string FieldError(JsonElement body, string field) => body.GetProperty("errors").GetProperty(field)[0].GetString()!;

    private async Task<int> CreateAsync()
    {
        var response = await _http.PostAsJsonAsync("/api/tasks", new { title = "x" });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
    }

    [Theory]
    [InlineData(null, "Task 999999 does not exist.")]
    [InlineData("nl", "Taak 999999 bestaat niet.")]
    [InlineData("fr", "La tâche 999999 n'existe pas.")]
    [InlineData("de", "Task 999999 does not exist.")]
    public async Task A_refusal_of_the_workflow_is_in_the_language_asked_for(string? language, string expected)
    {
        var (status, body) = await SendAsync(HttpMethod.Post, "/api/tasks", """{"title":"x","blockedBy":[999999]}""", language);

        Assert.Equal(HttpStatusCode.BadRequest, status);
        Assert.Equal(expected, FieldError(body, "BlockedBy"));
    }

    [Theory]
    [InlineData(null, "The field Title must be a string with a maximum length of 200.")]
    [InlineData("nl", "Het veld Title mag maximaal 200 tekens lang zijn.")]
    [InlineData("fr", "Le champ Title ne doit pas dépasser 200 caractères.")]
    public async Task A_refusal_of_the_body_rules_is_too_on_every_way_in(string? language, string expected)
    {
        var tooLong = $$"""{"title":"{{new string('x', 201)}}"}""";

        var created = await SendAsync(HttpMethod.Post, "/api/tasks", tooLong, language);
        var patched = await SendAsync(HttpMethod.Patch, $"/api/tasks/{await CreateAsync()}", tooLong, language);

        Assert.Equal(expected, FieldError(created.Body, "Title"));
        Assert.Equal(expected, FieldError(patched.Body, "Title"));
    }

    [Fact]
    public async Task A_missing_field_is_named_in_Dutch()
    {
        var (_, body) = await SendAsync(HttpMethod.Post, "/api/tasks", """{"title":""}""", "nl");

        Assert.Equal("Het veld Title is verplicht.", FieldError(body, "Title"));
    }

    [Fact]
    public async Task A_refused_move_keeps_its_English_title_and_explains_in_Dutch()
    {
        var id = await CreateAsync();
        Assert.Equal(HttpStatusCode.OK, (await _http.PostAsync($"/api/tasks/{id}/cancel", null)).StatusCode);

        var (status, body) = await SendAsync(HttpMethod.Post, $"/api/tasks/{id}/start", null, "nl");

        Assert.Equal(HttpStatusCode.Conflict, status);
        Assert.Equal("Task cannot be started", body.GetProperty("title").GetString());
        Assert.StartsWith($"Taak {id} ", body.GetProperty("detail").GetString());
        Assert.Contains("Geannuleerd", body.GetProperty("detail").GetString());
    }
}

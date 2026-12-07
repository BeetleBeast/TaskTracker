using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using TaskTracker.Api.Dtos;

namespace TaskTracker.Tests;

/// <summary>A task's location and coordinates: real HTTP into the real app and SQL Server.</summary>
public class LocationApiTests(ApiFixture api) : IClassFixture<ApiFixture>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    private readonly HttpClient _http = api.CreateClient();

    private async Task<TaskResponse> Create(object body)
    {
        var response = await _http.PostAsJsonAsync("/api/tasks", body, Json);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<TaskResponse>(Json))!;
    }

    private async Task<TaskResponse> Get(int id) => (await _http.GetFromJsonAsync<TaskResponse>($"/api/tasks/{id}", Json))!;

    private Task<HttpResponseMessage> Patch(int id, string json) =>
        _http.SendAsync(new HttpRequestMessage(HttpMethod.Patch, $"/api/tasks/{id}")
        {
            Content = new StringContent(json, System.Text.Encoding.UTF8, "application/merge-patch+json"),
        });

    private static async Task AssertInvalid(HttpResponseMessage response, string field)
    {
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.BadRequest, body);
        var errors = JsonDocument.Parse(body).RootElement.GetProperty("errors");
        Assert.Contains(errors.EnumerateObject(), p => p.Name.EndsWith(field, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task A_location_round_trips_trimmed_with_coordinates_to_six_places()
    {
        var created = await Create(new { title = "shop", location = "  Market 1, Gent ", latitude = 51.05431234m, longitude = 3.7253m });

        var read = await Get(created.Id);
        Assert.Equal("Market 1, Gent", read.Location);
        Assert.Equal(51.054312m, read.Latitude);
        Assert.Equal(3.7253m, read.Longitude);
    }

    [Fact]
    public async Task A_blank_location_is_none_and_coordinates_need_no_name()
    {
        var created = await Create(new { title = "spot", location = "   ", latitude = -90, longitude = 180 });

        Assert.Null(created.Location);
        Assert.Equal(-90m, created.Latitude);
        Assert.Equal(180m, created.Longitude);
    }

    [Theory]
    [InlineData("""{ "title": "x", "latitude": 10 }""", "longitude")]
    [InlineData("""{ "title": "x", "longitude": 10 }""", "latitude")]
    [InlineData("""{ "title": "x", "latitude": 90.5, "longitude": 0 }""", "latitude")]
    [InlineData("""{ "title": "x", "latitude": 0, "longitude": -180.5 }""", "longitude")]
    public async Task Half_or_out_of_range_coordinates_are_refused(string body, string field)
    {
        var response = await _http.PostAsync("/api/tasks", new StringContent(body, System.Text.Encoding.UTF8, "application/json"));

        await AssertInvalid(response, field);
    }

    [Fact]
    public async Task A_location_longer_than_200_characters_is_refused()
    {
        var response = await _http.PostAsJsonAsync("/api/tasks", new { title = "x", location = new string('a', 201) }, Json);

        await AssertInvalid(response, "location");
    }

    [Fact]
    public async Task A_patch_of_other_fields_keeps_the_location_and_null_clears_it()
    {
        var task = await Create(new { title = "keep", location = "Here", latitude = 1, longitude = 2 });

        Assert.Equal(HttpStatusCode.OK, (await Patch(task.Id, """{ "priority": 5 }""")).StatusCode);
        var kept = await Get(task.Id);
        Assert.Equal(("Here", 1m, 2m), (kept.Location, kept.Latitude, kept.Longitude));

        Assert.Equal(HttpStatusCode.OK, (await Patch(task.Id, """{ "location": null, "latitude": null, "longitude": null }""")).StatusCode);
        var cleared = await Get(task.Id);
        Assert.Null(cleared.Location);
        Assert.Null(cleared.Latitude);
        Assert.Null(cleared.Longitude);
    }

    [Fact]
    public async Task A_patch_that_would_leave_one_coordinate_is_refused()
    {
        var task = await Create(new { title = "pair", latitude = 1, longitude = 2 });

        await AssertInvalid(await Patch(task.Id, """{ "latitude": null }"""), "latitude");
    }

    [Fact]
    public async Task A_put_replaces_the_location_like_every_other_field()
    {
        var task = await Create(new { title = "put", location = "Old" });

        var response = await _http.PutAsJsonAsync($"/api/tasks/{task.Id}", new { title = "put", status = "ToDo" }, Json);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Null((await Get(task.Id)).Location);
    }

    [Fact]
    public async Task The_location_of_a_done_task_is_locked()
    {
        var task = await Create(new { title = "done", status = "Done", location = "There" });

        var response = await Patch(task.Id, """{ "location": "Elsewhere" }""");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("There", (await Get(task.Id)).Location);
    }

    [Fact]
    public async Task A_copy_and_an_import_carry_the_location()
    {
        var source = await Create(new { title = "template", location = "Hall", latitude = 3, longitude = 4 });

        var copied = await _http.PostAsJsonAsync($"/api/tasks/{source.Id}/copy", new { }, Json);
        var copy = (await copied.Content.ReadFromJsonAsync<CopyTaskResponse>(Json))!.Root;
        Assert.Equal(("Hall", 3m, 4m), (copy.Location, copy.Latitude, copy.Longitude));

        var imported = await _http.PostAsJsonAsync("/api/tasks/import", new
        {
            tasks = new object[] { new { title = "imported", location = "Pier", latitude = 5, longitude = 6 } },
        }, Json);
        Assert.Equal(HttpStatusCode.Created, imported.StatusCode);
        var item = (await imported.Content.ReadFromJsonAsync<ImportResponse>(Json))!.Items.Single();
        Assert.Equal(("Pier", 5m, 6m), (item.Location, item.Latitude, item.Longitude));
    }
}

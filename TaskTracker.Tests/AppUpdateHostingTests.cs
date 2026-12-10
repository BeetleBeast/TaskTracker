using System.Net;

namespace TaskTracker.Tests;

/// <summary>The phone app's update files under /app-update: the newest screens (latest.json and a zip) and the APK.</summary>
public class AppUpdateHostingTests
    : IClassFixture<AppUpdateHostingTests.WithFolder>, IClassFixture<AppUpdateHostingTests.Keyed>, IClassFixture<AppUpdateHostingTests.WithoutFolder>
{
    private readonly HttpClient _http;
    private readonly HttpClient _keyed;
    private readonly HttpClient _without;

    public AppUpdateHostingTests(WithFolder withFolder, Keyed keyed, WithoutFolder without)
    {
        _http = withFolder.CreateClient();
        _keyed = keyed.CreateClient();
        _without = without.CreateClient();
    }

    [Fact]
    public async Task Latest_json_is_served_without_cache()
    {
        var response = await _http.GetAsync("/app-update/latest.json");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
        Assert.Contains("no-cache", response.Headers.CacheControl?.ToString());
        Assert.Contains("20261210.1432", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task The_apk_is_served_as_an_android_package()
    {
        var response = await _http.GetAsync("/app-update/apk/TaskTracker.apk");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/vnd.android.package-archive", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task The_zip_is_served()
    {
        var response = await _http.GetAsync("/app-update/20261210.1432.zip");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/zip", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task A_missing_file_is_404()
    {
        var response = await _http.GetAsync("/app-update/20200101.0000.zip");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task App_update_files_need_no_key()
    {
        var response = await _keyed.GetAsync("/app-update/latest.json");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Without_the_folder_nothing_is_served()
    {
        var response = await _without.GetAsync("/app-update/latest.json");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    public sealed class WithFolder() : HardenedApiFactory(new() { ["AppUpdate:Path"] = TestAppUpdateFolder.Create() });

    public sealed class Keyed() : HardenedApiFactory(new()
    {
        ["AppUpdate:Path"] = TestAppUpdateFolder.Create(),
        ["Auth:ApiKeys:0"] = "k",
    });

    public sealed class WithoutFolder() : HardenedApiFactory();
}

/// <summary>A throwaway /app-update folder: latest.json, one zip and the APK in apk/.</summary>
public static class TestAppUpdateFolder
{
    public static string Create()
    {
        var root = Path.Combine(Path.GetTempPath(), $"tt_appupdate_{Guid.NewGuid():N}");
        Directory.CreateDirectory(Path.Combine(root, "apk"));
        File.WriteAllText(Path.Combine(root, "latest.json"),
            "{\"version\":\"20261210.1432\",\"url\":\"https://tasks.example/app-update/20261210.1432.zip\",\"checksum\":\"00\",\"minNative\":\"0.0.1\"}");
        File.WriteAllBytes(Path.Combine(root, "20261210.1432.zip"), [0x50, 0x4B, 0x05, 0x06, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0]);
        File.WriteAllBytes(Path.Combine(root, "apk", "TaskTracker.apk"), [0x50, 0x4B, 0x03, 0x04]);
        return root;
    }
}

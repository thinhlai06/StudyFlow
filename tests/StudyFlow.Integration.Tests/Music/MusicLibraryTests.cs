using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using StudyFlow.Application.Modules.Music;
using StudyFlow.Domain.Modules.Music;

namespace StudyFlow.Integration.Tests.Music;

public sealed class MusicLibraryTests(PostgresDatabaseFixture db) : IClassFixture<PostgresDatabaseFixture>
{
    private const string Path = "/api/music";
    private const string VideoUrl = "https://youtu.be/dQw4w9WgXcQ?t=15";

    [Fact]
    public async Task Ac02_NonYouTubeUrlReturnsFieldError()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        var stub = new MetadataStub(new YouTubeMetadata(YouTubeMetadataStatus.Found));
        using var testFactory = WithMetadata(factory, stub);
        using var client = TestSupport.NewClient(testFactory);
        var owner = await TestSupport.OpenNewSpaceAsync(client);
        using var response = await TestSupport.SendAsync(client, HttpMethod.Post, "/api/music", owner,
            """{"url":"https://example.com/watch?v=dQw4w9WgXcQ"}""");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True((await TestSupport.ReadJsonAsync(response)).GetProperty("errors").TryGetProperty("url", out _));
        Assert.Equal(0, stub.Calls);
    }

    [Fact]
    public async Task Ac01_Ac05_FocusPageIncludesTheMusicLibrary()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);
        var html = await client.GetStringAsync("/tap-trung");
        Assert.Contains("data-music-panel", html);
        Assert.Contains("id=\"music-add-details\"", html);
        Assert.Contains("id=\"music-count\"", html);
        Assert.Contains("id=\"music-delete-dialog\"", html);
    }

    [Fact]
    public async Task Ac01_Ac04_Ac05_Ac07_StoreRenameDeleteAndIsolateLibraryItems()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        var stub = new MetadataStub(new YouTubeMetadata(YouTubeMetadataStatus.Found, "Nhạc tập trung", "https://i9.ytimg.com/list.jpg"));
        using var testFactory = WithMetadata(factory, stub);
        using var client = TestSupport.NewClient(testFactory);
        var owner = await TestSupport.OpenNewSpaceAsync(client);
        var other = await TestSupport.OpenNewSpaceAsync(client);
        var video = await Json(client, HttpMethod.Post, Path, owner, HttpStatusCode.Created, new { url = VideoUrl });
        Assert.Equal("dQw4w9WgXcQ", video.GetProperty("videoId").GetString());
        Assert.Equal("Nhạc tập trung", video.GetProperty("title").GetString());
        Assert.Equal("https://i.ytimg.com/vi/dQw4w9WgXcQ/hqdefault.jpg", video.GetProperty("thumbUrl").GetString());
        var playlist = await Json(client, HttpMethod.Post, Path, owner, HttpStatusCode.Created,
            new { url = "https://www.youtube.com/playlist?list=PL1234567890", title = "Tên playlist" });
        Assert.Equal("PL1234567890", playlist.GetProperty("playlistId").GetString());
        Assert.Equal(JsonValueKind.Null, playlist.GetProperty("videoId").ValueKind);
        Assert.Equal("https://i9.ytimg.com/list.jpg", playlist.GetProperty("thumbUrl").GetString());
        var list = await Json(client, HttpMethod.Get, Path, owner, HttpStatusCode.OK);
        Assert.Equal(video.GetProperty("id").GetGuid(), list[0].GetProperty("id").GetGuid());
        Assert.Equal(1, list[1].GetProperty("sortOrder").GetInt32());
        Assert.Empty((await Json(client, HttpMethod.Get, Path, other, HttpStatusCode.OK)).EnumerateArray());

        var target = $"{Path}/{video.GetProperty("id").GetGuid()}";
        await Json(client, HttpMethod.Put, target, other, HttpStatusCode.NotFound, new { title = "Tên khác" });
        await Json(client, HttpMethod.Delete, target, other, HttpStatusCode.NotFound);
        foreach (var invalid in new[] { " ", new string('a', 201) })
        {
            var problem = await Json(client, HttpMethod.Put, target, owner, HttpStatusCode.BadRequest, new { title = invalid });
            Assert.True(problem.GetProperty("errors").TryGetProperty("title", out _));
        }
        var updated = await Json(client, HttpMethod.Put, target, owner, HttpStatusCode.OK, new { title = "  Tên mới  " });
        Assert.Equal("Tên mới", updated.GetProperty("title").GetString());
        await Json(client, HttpMethod.Delete, target, owner, HttpStatusCode.NoContent);
        Assert.Single((await Json(client, HttpMethod.Get, Path, owner, HttpStatusCode.OK)).EnumerateArray());
    }

    [Theory]
    [InlineData(YouTubeMetadataStatus.EmbeddingDenied, "không cho phép nhúng")]
    [InlineData(YouTubeMetadataStatus.Missing, "Không tìm thấy")]
    public async Task Ac03_MetadataRejectionsAreLocalizedAndDoNotWrite(YouTubeMetadataStatus status, string expectedMessage)
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var testFactory = WithMetadata(factory, new MetadataStub(new YouTubeMetadata(status)));
        using var client = TestSupport.NewClient(testFactory);
        var owner = await TestSupport.OpenNewSpaceAsync(client);
        var problem = await Json(client, HttpMethod.Post, Path, owner, HttpStatusCode.BadRequest, new { url = VideoUrl });
        Assert.Contains(expectedMessage, problem.GetProperty("errors").GetProperty("url")[0].GetString());
        Assert.Empty((await Json(client, HttpMethod.Get, Path, owner, HttpStatusCode.OK)).EnumerateArray());
    }

    [Fact]
    public async Task Ac01_UsesFallbackTitleWhenMetadataIsUnavailable()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var testFactory = WithMetadata(factory, new MetadataStub(new YouTubeMetadata(YouTubeMetadataStatus.Unavailable)));
        using var client = TestSupport.NewClient(testFactory);
        var owner = await TestSupport.OpenNewSpaceAsync(client);
        using var response = await TestSupport.SendAsync(client, HttpMethod.Post, Path, owner,
            JsonSerializer.Serialize(new { url = VideoUrl }));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal("true", Assert.Single(response.Headers.GetValues("X-StudyFlow-Title-Fallback")));
        Assert.Equal("Video YouTube", (await TestSupport.ReadJsonAsync(response)).GetProperty("title").GetString());
    }

    [Fact]
    public async Task Ac06_ConcurrentAddsCannotExceed50Items()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var testFactory = WithMetadata(factory, new MetadataStub(new YouTubeMetadata(YouTubeMetadataStatus.Found, "Nhạc")));
        using var client = TestSupport.NewClient(testFactory);
        var owner = await TestSupport.OpenNewSpaceAsync(client);
        await using (var context = db.CreateContext(Guid.ParseExact(owner, "N")))
        {
            context.AddRange(Enumerable.Range(0, 49).Select(i => new MusicItem($"Nhạc {i}", "dQw4w9WgXcQ", null)));
            await context.SaveChangesAsync();
        }
        var payload = JsonSerializer.Serialize(new { url = VideoUrl });
        var responses = await Task.WhenAll(Enumerable.Range(0, 2)
            .Select(_ => TestSupport.SendAsync(client, HttpMethod.Post, Path, owner, payload)));
        try
        {
            Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Created);
            var rejected = Assert.Single(responses, response => response.StatusCode == HttpStatusCode.UnprocessableEntity);
            Assert.Contains("50 mục", (await TestSupport.ReadJsonAsync(rejected)).GetProperty("detail").GetString());
        }
        finally
        {
            foreach (var response in responses) response.Dispose();
        }
        Assert.Equal(50, (await Json(client, HttpMethod.Get, Path, owner, HttpStatusCode.OK)).GetArrayLength());
    }

    private static WebApplicationFactory<Program> WithMetadata(StudyFlowWebFactory factory, MetadataStub stub) =>
        factory.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
        {
            services.RemoveAll<IYouTubeMetadataClient>();
            services.AddSingleton<IYouTubeMetadataClient>(stub);
        }));

    private static async Task<JsonElement> Json(HttpClient client, HttpMethod method, string url, string owner,
        HttpStatusCode expected, object? body = null)
    {
        using var response = await TestSupport.SendAsync(client, method, url, owner, body is null ? null : JsonSerializer.Serialize(body));
        Assert.Equal(expected, response.StatusCode);
        return expected == HttpStatusCode.NoContent ? default : await TestSupport.ReadJsonAsync(response);
    }

    private sealed class MetadataStub(YouTubeMetadata metadata) : IYouTubeMetadataClient
    {
        private int calls;
        public int Calls => calls;

        public Task<YouTubeMetadata> GetAsync(YouTubeSource source, CancellationToken ct)
        {
            Interlocked.Increment(ref calls);
            return Task.FromResult(metadata);
        }
    }
}

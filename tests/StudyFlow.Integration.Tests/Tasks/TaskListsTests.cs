using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using StudyFlow.Domain.Modules.Tasks;

namespace StudyFlow.Integration.Tests.Tasks;

public sealed class TaskListsTests(PostgresDatabaseFixture db) : IClassFixture<PostgresDatabaseFixture>
{
    private const string Path = "/api/task-lists";

    [Fact]
    public async Task Ac01_Ac02_Ac05_Ac07_TasksPageServesTheListControlsAndAssets()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);
        var html = await client.GetStringAsync("/viec");

        Assert.Contains("data-api=\"/api/task-lists\"", html);
        Assert.Contains("role=\"tablist\"", html);
        Assert.Contains("id=\"task-list-add\"", html);
        Assert.Contains("aria-describedby=\"task-list-delete-text\"", html);
        Assert.Contains("<progress id=\"task-list-progress\"", html);
        Assert.Contains("id=\"task-lists-loading\" class=\"sf-card p-3\" role=\"status\" hidden", html);
        Assert.Contains("Tên danh sách (bắt buộc)", html);
        Assert.Contains("id=\"task-list-color-preview\"", html);
        Assert.Contains("id=\"task-list-swatches\"", html);
        Assert.Contains("id=\"task-filter-bar\"", html);
        Assert.Contains("id=\"task-loading-skeleton\"", html);
        Assert.Contains("id=\"task-empty-state\"", html);
        Assert.Contains("id=\"task-success-toast\"", html);
        Assert.Equal(2, html.Split("aria-label=\"Đóng\" data-task-list-close").Length - 1);
        Assert.Contains("data-task-list-cancel", html);
        using var script = await client.GetAsync("/tasks/lists.js");
        using var style = await client.GetAsync("/tasks/tasks.css");
        Assert.Equal(HttpStatusCode.OK, script.StatusCode);
        Assert.Equal(HttpStatusCode.OK, style.StatusCode);
    }

    [Fact]
    public async Task Ac01_ConcurrentFirstLoadsReturnTheSameDefaultList()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);
        var cookie = await TestSupport.OpenNewSpaceAsync(client);
        var loads = await Task.WhenAll(Enumerable.Range(0, 6).Select(_ => ReadLists(client, cookie)));

        var first = Assert.Single(loads[0].EnumerateArray());
        Assert.Equal("Việc của tôi", first.GetProperty("name").GetString());
        Assert.All(loads, lists => Assert.Equal(Id(first), Id(Assert.Single(lists.EnumerateArray()))));
    }

    [Fact]
    public async Task Ac02_Ac03_CreateAppendsAndEditPersists()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);
        var cookie = await TestSupport.OpenNewSpaceAsync(client);
        await ReadLists(client, cookie);
        using var created = await TestSupport.SendAsync(client, HttpMethod.Post, Path, cookie, Input("Toán", "#DB2777"));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var item = await TestSupport.ReadJsonAsync(created);
        Assert.Equal(1, item.GetProperty("sortOrder").GetInt32());
        Assert.Equal($"{Path}/{Id(item)}", created.Headers.Location?.OriginalString);

        using var updated = await TestSupport.SendAsync(client, HttpMethod.Put, $"{Path}/{Id(item)}", cookie,
            JsonSerializer.Serialize(new { name = "Văn", colorHex = "#059669", sortOrder = -1 }));
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        var saved = (await ReadLists(client, cookie))[0];
        Assert.Equal(Id(item), Id(saved));
        Assert.Equal("Văn", saved.GetProperty("name").GetString());
        Assert.Equal("#059669", saved.GetProperty("colorHex").GetString());
    }

    [Theory]
    [InlineData(" ", "#2563EB", "name")]
    [InlineData(null, "#2563EB", "name")]
    [InlineData("Tên", "#xyz123", "colorHex")]
    public async Task Ac04_InvalidInputReturnsFieldErrorsWithoutSaving(string? name, string color, string field)
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);
        var cookie = await TestSupport.OpenNewSpaceAsync(client);
        using var bad = await TestSupport.SendAsync(client, HttpMethod.Post, Path, cookie,
            Input(name ?? new string('a', 101), color));
        Assert.Equal(HttpStatusCode.BadRequest, bad.StatusCode);
        Assert.True((await TestSupport.ReadJsonAsync(bad)).GetProperty("errors").TryGetProperty(field, out _));
        Assert.Equal("Việc của tôi", Assert.Single((await ReadLists(client, cookie)).EnumerateArray()).GetProperty("name").GetString());
    }

    [Fact]
    public async Task Ac05_Ac06_Ac07_ProgressCascadeAndDefaultAfterDeletingLastList()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);
        var cookie = await TestSupport.OpenNewSpaceAsync(client);
        var listId = Id(Assert.Single((await ReadLists(client, cookie)).EnumerateArray()));
        await using var context = db.CreateContext(Guid.ParseExact(cookie, "N"));
        for (var index = 0; index < 7; index++)
        {
            var entry = context.Add(new StudyTask(listId, $"Việc {index}"));
            if (index < 4)
                entry.Property(task => task.CompletedAt).CurrentValue = new DateTime(2026, 12, 10, 0, 0, 0, DateTimeKind.Utc);
        }
        await context.SaveChangesAsync();

        var before = Assert.Single((await ReadLists(client, cookie)).EnumerateArray());
        Assert.Equal(7, before.GetProperty("total").GetInt32());
        Assert.Equal(3, before.GetProperty("remaining").GetInt32());
        using var deleted = await TestSupport.SendAsync(client, HttpMethod.Delete, $"{Path}/{listId}", cookie);
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.False(await context.Set<StudyTask>().AnyAsync(task => task.ListId == listId));
        var after = Assert.Single((await ReadLists(client, cookie)).EnumerateArray());
        Assert.Equal(listId, Id(after));
        Assert.Equal("Việc của tôi", after.GetProperty("name").GetString());
        Assert.Equal(0, after.GetProperty("total").GetInt32());
    }

    [Fact]
    public async Task Ac08_SpacesCannotSeeOrChangeEachOthersLists()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);
        var a = await TestSupport.OpenNewSpaceAsync(client);
        var b = await TestSupport.OpenNewSpaceAsync(client);
        var aId = Id(Assert.Single((await ReadLists(client, a)).EnumerateArray()));
        var bId = Id(Assert.Single((await ReadLists(client, b)).EnumerateArray()));
        Assert.NotEqual(aId, bId);

        using var update = await TestSupport.SendAsync(client, HttpMethod.Put, $"{Path}/{aId}", b, Input("Ngoài", "#2563EB"));
        using var delete = await TestSupport.SendAsync(client, HttpMethod.Delete, $"{Path}/{aId}", b);
        Assert.Equal(HttpStatusCode.NotFound, update.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, delete.StatusCode);
        Assert.Equal(aId, Id(Assert.Single((await ReadLists(client, a)).EnumerateArray())));
    }

    private static Guid Id(JsonElement list) => list.GetProperty("id").GetGuid();
    private static string Input(string name, string colorHex) => JsonSerializer.Serialize(new { name, colorHex });

    private static async Task<JsonElement> ReadLists(HttpClient client, string cookie)
    {
        using var response = await TestSupport.SendAsync(client, HttpMethod.Get, Path, cookie);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await TestSupport.ReadJsonAsync(response);
    }
}

using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Domain.Modules.Tasks;

namespace StudyFlow.Integration.Tests.Tasks;

public sealed class StudyTasksTests(PostgresDatabaseFixture db) : IClassFixture<PostgresDatabaseFixture>
{
    [Fact]
    public async Task Ac01_Ac02_Ac03_Ac06_CreateEditToggleAndDelete()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);
        var cookie = await TestSupport.OpenNewSpaceAsync(client);
        var listId = await ListId(client, cookie);
        var task = await Create(client, cookie, new { listId, title = "Ôn Toán" });
        var path = $"/api/tasks/{task.GetProperty("id").GetGuid()}";
        Assert.Equal("Normal", task.GetProperty("priority").GetString());
        Assert.Equal(JsonValueKind.Null, task.GetProperty("dueAt").ValueKind);
        var dueAt = new DateTime(2026, 12, 24, 10, 0, 0, DateTimeKind.Utc);
        var updated = await Request(client, HttpMethod.Put, path, cookie, HttpStatusCode.OK,
            new { listId, title = "Ôn Văn", note = "Chương 1", dueAt, priority = "Low", estimateMin = 20 });
        var read = await Request(client, HttpMethod.Get, path, cookie, HttpStatusCode.OK);
        Assert.Equal("Low", read.GetProperty("priority").GetString());
        Assert.Equal(dueAt, read.GetProperty("dueAt").GetDateTime());
        Assert.Equal("Chương 1", updated.GetProperty("note").GetString());
        var checkedTask = await Request(client, HttpMethod.Patch, path + "/toggle", cookie, HttpStatusCode.OK);
        Assert.Equal(JsonValueKind.String, checkedTask.GetProperty("completedAt").ValueKind);
        var uncheckedTask = await Request(client, HttpMethod.Patch, path + "/toggle", cookie, HttpStatusCode.OK);
        Assert.Equal(JsonValueKind.Null, uncheckedTask.GetProperty("completedAt").ValueKind);
        await Request(client, HttpMethod.Delete, path, cookie, HttpStatusCode.NoContent);
        await Request(client, HttpMethod.Get, path, cookie, HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Ac04_Ac05_ListOrderAndFieldValidation()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);
        var cookie = await TestSupport.OpenNewSpaceAsync(client);
        var listId = await ListId(client, cookie);
        var dueAt = new DateTime(2026, 12, 24, 10, 0, 0, DateTimeKind.Utc);
        await Create(client, cookie, new { listId, title = "Không hạn" });
        await Create(client, cookie, new { listId, title = "Sau", dueAt = dueAt.AddDays(1) });
        await Create(client, cookie, new { listId, title = "Trước", dueAt });
        var page = await Request(client, HttpMethod.Get, $"/api/tasks?listId={listId}", cookie, HttpStatusCode.OK);
        Assert.Equal<string>(["Trước", "Sau", "Không hạn"], page.GetProperty("items").EnumerateArray()
            .Select(item => item.GetProperty("title").GetString()!).ToArray());
        var bad = await Request(client, HttpMethod.Post, "/api/tasks", cookie, HttpStatusCode.BadRequest,
            new { listId, title = " ", note = new string('a', 2001), estimateMin = 0, planId = Guid.NewGuid() });
        foreach (var key in new[] { "title", "note", "estimateMin", "planId" })
            Assert.True(bad.GetProperty("errors").TryGetProperty(key, out _));
        await Request(client, HttpMethod.Get, $"/api/tasks?planId={Guid.NewGuid()}", cookie, HttpStatusCode.BadRequest);
        foreach (var duration in new[] { -1, 1441 })
        {
            var invalid = await Request(client, HttpMethod.Post, "/api/tasks", cookie, HttpStatusCode.BadRequest,
                new { listId, title = new string('a', 201), estimateMin = duration });
            Assert.True(invalid.GetProperty("errors").TryGetProperty("title", out _));
            Assert.True(invalid.GetProperty("errors").TryGetProperty("estimateMin", out _));
        }
    }

    [Fact]
    public async Task Ac07_RejectsThe1001stTask()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);
        var cookie = await TestSupport.OpenNewSpaceAsync(client);
        var listId = await ListId(client, cookie);
        await using var context = db.CreateContext(Guid.ParseExact(cookie, "N"));
        context.AddRange(Enumerable.Range(0, 1000).Select(i => new StudyTask(listId, $"Việc {i}")));
        await context.SaveChangesAsync();
        await Request(client, HttpMethod.Post, "/api/tasks", cookie, HttpStatusCode.UnprocessableEntity,
            new { listId, title = "Vượt trần" });
        Assert.Equal(1000, await context.Set<StudyTask>().CountAsync());
    }

    [Fact]
    public async Task Ac08_Ac09_Ac10_SubjectsStudyLogsAndOwnersAreIsolated()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);
        var a = await TestSupport.OpenNewSpaceAsync(client);
        var b = await TestSupport.OpenNewSpaceAsync(client);
        var listId = await ListId(client, a);
        var subject = await Request(client, HttpMethod.Post, "/api/subjects", a, HttpStatusCode.Created,
            new { name = "Ôn tập US-18", colorHex = "#2563EB" });
        var subjectId = subject.GetProperty("id").GetGuid();
        var task = await Create(client, a, new { listId, title = "Việc riêng", subjectId });
        var taskId = task.GetProperty("id").GetGuid();
        var subjectWithUsage = await Request(client, HttpMethod.Get, $"/api/subjects/{subjectId}", a, HttpStatusCode.OK);
        Assert.Equal(1, subjectWithUsage.GetProperty("taskCount").GetInt32());
        var path = $"/api/tasks/{taskId}";
        foreach (var method in new[] { HttpMethod.Get, HttpMethod.Delete, HttpMethod.Put })
            await Request(client, method, path, b, HttpStatusCode.NotFound,
                method == HttpMethod.Put ? new { listId, title = "Việc riêng" } : null);
        await Request(client, HttpMethod.Patch, path + "/toggle", b, HttpStatusCode.NotFound);
        await Request(client, HttpMethod.Post, "/api/tasks", b, HttpStatusCode.BadRequest, new { listId, title = "Việc riêng" });
        var listed = await Request(client, HttpMethod.Get, "/api/tasks", b, HttpStatusCode.OK);
        Assert.Empty(listed.GetProperty("items").EnumerateArray());
        var now = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var input = new { type = "Focus", minutes = 15, endedAtUtc = now, sessionKey = "us18-task-test", taskId };
        await Request(client, HttpMethod.Post, "/api/studylogs", b, HttpStatusCode.BadRequest, input);
        await Request(client, HttpMethod.Post, "/api/studylogs", a, HttpStatusCode.BadRequest,
            new { input.type, input.minutes, input.endedAtUtc, input.sessionKey, taskId = Guid.NewGuid() });
        var log = await Request(client, HttpMethod.Post, "/api/studylogs", a, HttpStatusCode.Created, input);
        Assert.Equal(taskId, log.GetProperty("taskId").GetGuid());
        await Request(client, HttpMethod.Delete, $"/api/subjects/{subjectId}", a, HttpStatusCode.NoContent);
        Assert.Equal(JsonValueKind.Null, (await Request(client, HttpMethod.Get, path, a, HttpStatusCode.OK)).GetProperty("subjectId").ValueKind);
        await Request(client, HttpMethod.Delete, path, a, HttpStatusCode.NoContent);
        await using var context = db.CreateContext(Guid.ParseExact(a, "N"));
        var persistedLog = await context.Set<StudyFlow.Domain.Modules.Focus.StudyLog>().SingleAsync();
        Assert.Null(persistedLog.TaskId);
    }

    [Fact]
    public async Task Ac01_Ac02_Ac03_Ac06_Ac12_TasksPageExposesRequiredControls()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);
        var html = await client.GetStringAsync("/viec");
        foreach (var id in new[] { "task-quick-form", "task-editor", "task-completed", "task-delete-modal", "task-error-toast" })
        {
            Assert.Contains($"id=\"{id}\"", html);
        }
    }

    [Fact]
    public async Task Ac11_TodayShowsEmptyTaskWidgetWithAnAction()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);
        var html = await client.GetStringAsync("/");
        Assert.Contains("Hôm nay không có việc đến hạn", html);
        Assert.Contains("Thêm việc", html);
    }

    [Fact]
    public async Task Ac11_TodayListsFiveTasksAcrossListsWithOverdueFirstAndExcludesTomorrow()
    {
        var now = new DateTime(2026, 12, 15, 15, 0, 0, DateTimeKind.Utc);
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var fixedFactory = factory.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
        {
            services.RemoveAll<IClock>();
            services.AddSingleton<IClock>(new FixedClock(now));
        }));
        using var client = TestSupport.NewClient(fixedFactory);
        var cookie = await TestSupport.OpenNewSpaceAsync(client);
        var first = await ListId(client, cookie);
        var other = (await Request(client, HttpMethod.Post, "/api/task-lists", cookie, HttpStatusCode.Created,
            new { name = "Danh sách khác", colorHex = "#2563EB" })).GetProperty("id").GetGuid();
        for (var index = 0; index < 7; index++)
        {
            await Create(client, cookie, new { listId = index % 2 == 0 ? first : other,
                title = $"Việc đến hạn {index}", dueAt = now.AddMinutes(30 * (index - 2)) });
        }
        await Create(client, cookie, new { listId = first, title = "Việc thuộc ngày mai", dueAt = now.AddHours(2) });
        using var response = await TestSupport.SendAsync(client, HttpMethod.Get, "/", cookie);
        var html = await response.Content.ReadAsStringAsync();
        Assert.Contains("6 việc, 2 quá hạn", html);
        Assert.Contains("Xem tất cả", html);
        Assert.True(html.IndexOf("Việc đến hạn 0", StringComparison.Ordinal) < html.IndexOf("Việc đến hạn 4", StringComparison.Ordinal));
        Assert.DoesNotContain("Việc đến hạn 5", html);
        Assert.DoesNotContain("Việc thuộc ngày mai", html);
    }

    [Fact]
    public async Task Ac10_TodayWidget_ExposesInlineToggleCheckbox_PersistsToggleAndUndo_AndIsolatesTwoSpaces()
    {
        var now = new DateTime(2026, 12, 15, 10, 0, 0, DateTimeKind.Utc);
        using var factory = new StudyFlowWebFactory(db.ConnectionString)
            .WithWebHostBuilder(builder => builder.ConfigureServices(services =>
            {
                services.RemoveAll<IClock>();
                services.AddSingleton<IClock>(new FixedClock(now));
            }));
        using var client = TestSupport.NewClient(factory);
        var spaceA = await TestSupport.OpenNewSpaceAsync(client);
        var spaceB = await TestSupport.OpenNewSpaceAsync(client);
        var listId = await ListId(client, spaceA);

        var overdue = await Create(client, spaceA, new { listId, title = "Nộp bài giải tích", dueAt = now.AddHours(-1) });
        var dueToday = await Create(client, spaceA, new { listId, title = "Ôn từ vựng IELTS", dueAt = now.AddHours(2) });
        var overdueId = overdue.GetProperty("id").GetGuid();
        var dueTodayId = dueToday.GetProperty("id").GetGuid();

        using var initialRes = await TestSupport.SendAsync(client, HttpMethod.Get, "/", spaceA);
        Assert.Equal(HttpStatusCode.OK, initialRes.StatusCode);
        var initialHtml = await initialRes.Content.ReadAsStringAsync();
        Assert.Contains("data-sf-today-tasks", initialHtml, StringComparison.Ordinal);
        Assert.Contains($"data-task-id=\"{overdueId}\"", initialHtml, StringComparison.Ordinal);
        Assert.Contains($"data-task-id=\"{dueTodayId}\"", initialHtml, StringComparison.Ordinal);
        Assert.Contains("data-sf-today-task-toggle", initialHtml, StringComparison.Ordinal);
        Assert.Contains("aria-label=\"Đánh dấu xong: Nộp bài giải tích\"", initialHtml, StringComparison.Ordinal);
        Assert.Contains("id=\"sf-today-task-undo\"", initialHtml, StringComparison.Ordinal);
        Assert.Contains("/tasks/today-tasks.js?v=", initialHtml, StringComparison.Ordinal);
        Assert.Contains("2 việc, 1 quá hạn", initialHtml, StringComparison.Ordinal);

        // R1: Space B cannot toggle Space A's task or see it on /.
        await Request(client, HttpMethod.Patch, $"/api/tasks/{overdueId}/toggle", spaceB, HttpStatusCode.NotFound);
        using var spaceBRes = await TestSupport.SendAsync(client, HttpMethod.Get, "/", spaceB);
        var spaceBHtml = await spaceBRes.Content.ReadAsStringAsync();
        Assert.DoesNotContain("Nộp bài giải tích", spaceBHtml, StringComparison.Ordinal);

        // Toggle overdue task -> persists across reload.
        await Request(client, HttpMethod.Patch, $"/api/tasks/{overdueId}/toggle", spaceA, HttpStatusCode.OK);
        using var afterToggleRes = await TestSupport.SendAsync(client, HttpMethod.Get, "/", spaceA);
        var afterToggleHtml = await afterToggleRes.Content.ReadAsStringAsync();
        Assert.DoesNotContain($"data-task-id=\"{overdueId}\"", afterToggleHtml, StringComparison.Ordinal);
        Assert.Contains($"data-task-id=\"{dueTodayId}\"", afterToggleHtml, StringComparison.Ordinal);
        Assert.Contains("1 việc", afterToggleHtml, StringComparison.Ordinal);
        Assert.DoesNotContain("quá hạn", afterToggleHtml, StringComparison.Ordinal);

        // Undo toggle -> restores task and overdue count across reload.
        await Request(client, HttpMethod.Patch, $"/api/tasks/{overdueId}/toggle", spaceA, HttpStatusCode.OK);
        using var afterUndoRes = await TestSupport.SendAsync(client, HttpMethod.Get, "/", spaceA);
        var afterUndoHtml = await afterUndoRes.Content.ReadAsStringAsync();
        Assert.Contains($"data-task-id=\"{overdueId}\"", afterUndoHtml, StringComparison.Ordinal);
        Assert.Contains("2 việc, 1 quá hạn", afterUndoHtml, StringComparison.Ordinal);

        // Complete both tasks -> empty state visible and pill hidden on reload.
        await Request(client, HttpMethod.Patch, $"/api/tasks/{overdueId}/toggle", spaceA, HttpStatusCode.OK);
        await Request(client, HttpMethod.Patch, $"/api/tasks/{dueTodayId}/toggle", spaceA, HttpStatusCode.OK);
        using var emptyRes = await TestSupport.SendAsync(client, HttpMethod.Get, "/", spaceA);
        var emptyHtml = await emptyRes.Content.ReadAsStringAsync();
        Assert.Contains("data-total=\"0\" data-overdue=\"0\"", emptyHtml, StringComparison.Ordinal);
        Assert.Contains("data-sf-today-tasks-pill aria-live=\"polite\" hidden", emptyHtml, StringComparison.Ordinal);
        Assert.Contains("data-sf-today-tasks-body hidden", emptyHtml, StringComparison.Ordinal);
        Assert.DoesNotContain("data-sf-today-tasks-empty hidden", emptyHtml, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Ac10_TodayTasksAssets_UseSafeDomOnly_And44pxAccessibleTargets()
    {
        using var factory = new StudyFlowWebFactory();
        using var client = factory.CreateClient();

        using var jsRes = await client.GetAsync("/tasks/today-tasks.js");
        using var cssRes = await client.GetAsync("/today/today.css");
        Assert.Equal(HttpStatusCode.OK, jsRes.StatusCode);
        Assert.Equal(HttpStatusCode.OK, cssRes.StatusCode);

        var js = await jsRes.Content.ReadAsStringAsync();
        var css = await cssRes.Content.ReadAsStringAsync();

        Assert.Contains("/api/tasks", js, StringComparison.Ordinal);
        Assert.Contains("PATCH", js, StringComparison.Ordinal);
        Assert.Contains("DOMContentLoaded", js, StringComparison.Ordinal);
        Assert.Contains("6000", js, StringComparison.Ordinal);
        Assert.Contains("data-order-index", js, StringComparison.Ordinal);
        Assert.Contains("hidden.bs.toast", js, StringComparison.Ordinal);
        Assert.Contains("Đã đánh dấu hoàn thành.", js, StringComparison.Ordinal);
        Assert.Contains("textContent", js, StringComparison.Ordinal);
        Assert.DoesNotContain("innerHTML", js, StringComparison.Ordinal);
        Assert.DoesNotContain("outerHTML", js, StringComparison.Ordinal);
        Assert.DoesNotContain("insertAdjacentHTML", js, StringComparison.Ordinal);
        Assert.DoesNotContain("document.write", js, StringComparison.Ordinal);
        Assert.DoesNotContain("confirm(", js, StringComparison.Ordinal);

        Assert.Contains(".sf-today-task-check", css, StringComparison.Ordinal);
        Assert.Contains(".sf-today-toast--error", css, StringComparison.Ordinal);
        Assert.Contains("var(--sf-danger-tint)", css, StringComparison.Ordinal);
        Assert.Contains("var(--sf-danger-text)", css, StringComparison.Ordinal);
        Assert.Contains("width: 44px;", css, StringComparison.Ordinal);
        Assert.Contains("height: 44px;", css, StringComparison.Ordinal);
        Assert.Contains(".sf-today-empty[hidden]", css, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Ac04_OpenTasksEndpoint_ReturnsOnlyOpenTasksFilteredBySubject_AndIsolatesTwoSpaces()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);
        var spaceA = await TestSupport.OpenNewSpaceAsync(client);
        var spaceB = await TestSupport.OpenNewSpaceAsync(client);
        var listId = await ListId(client, spaceA);

        var mathId = (await Request(client, HttpMethod.Post, "/api/subjects", spaceA, HttpStatusCode.Created,
            new { name = "Toán 139", colorHex = "#2563EB" })).GetProperty("id").GetGuid();
        var engId = (await Request(client, HttpMethod.Post, "/api/subjects", spaceA, HttpStatusCode.Created,
            new { name = "Anh 139", colorHex = "#059669" })).GetProperty("id").GetGuid();

        var dueEarlier = new DateTime(2026, 12, 24, 8, 0, 0, DateTimeKind.Utc);
        var openMath = await Create(client, spaceA, new { listId, title = "Giải đề Toán", subjectId = mathId, dueAt = dueEarlier });
        var openEng = await Create(client, spaceA, new { listId, title = "Viết essay Anh", subjectId = engId, dueAt = dueEarlier.AddHours(2) });
        var doneMath = await Create(client, spaceA, new { listId, title = "Đã xong Toán", subjectId = mathId });
        await Request(client, HttpMethod.Patch, $"/api/tasks/{doneMath.GetProperty("id").GetGuid()}/toggle", spaceA, HttpStatusCode.OK);

        var allOpen = await Request(client, HttpMethod.Get, "/api/tasks/open", spaceA, HttpStatusCode.OK);
        var titles = allOpen.EnumerateArray().Select(item => item.GetProperty("title").GetString()!).ToArray();
        Assert.Equal<string>(["Giải đề Toán", "Viết essay Anh"], titles);
        Assert.Equal(openMath.GetProperty("id").GetGuid(), allOpen[0].GetProperty("id").GetGuid());
        Assert.Equal(mathId, allOpen[0].GetProperty("subjectId").GetGuid());
        Assert.Equal(openEng.GetProperty("id").GetGuid(), allOpen[1].GetProperty("id").GetGuid());

        var mathOnly = await Request(client, HttpMethod.Get, $"/api/tasks/open?subjectId={mathId}", spaceA, HttpStatusCode.OK);
        var mathItem = Assert.Single(mathOnly.EnumerateArray());
        Assert.Equal("Giải đề Toán", mathItem.GetProperty("title").GetString());

        var limited = await Request(client, HttpMethod.Get, "/api/tasks/open?limit=1", spaceA, HttpStatusCode.OK);
        Assert.Equal("Giải đề Toán", Assert.Single(limited.EnumerateArray()).GetProperty("title").GetString());

        await Request(client, HttpMethod.Get, "/api/tasks/open?limit=0", spaceA, HttpStatusCode.BadRequest);
        await Request(client, HttpMethod.Get, "/api/tasks/open?limit=201", spaceA, HttpStatusCode.BadRequest);

        // R1: Space B cannot see Space A's open tasks even with Space A's subjectId.
        var spaceBOpen = await Request(client, HttpMethod.Get, "/api/tasks/open", spaceB, HttpStatusCode.OK);
        Assert.Empty(spaceBOpen.EnumerateArray());
        var spaceBBySubject = await Request(client, HttpMethod.Get, $"/api/tasks/open?subjectId={mathId}", spaceB, HttpStatusCode.OK);
        Assert.Empty(spaceBBySubject.EnumerateArray());
    }

    [Fact]
    public async Task Ac03_TasksPage_ExposesFocusShortcutAndContextListGuidance()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);
        var html = await client.GetStringAsync("/viec");

        Assert.Contains("data-task-focus", html, StringComparison.Ordinal);
        Assert.Contains("ngữ cảnh", html, StringComparison.Ordinal);
        Assert.Contains("Môn học", html, StringComparison.Ordinal);

        var js = await client.GetStringAsync("/tasks/tasks.js");
        Assert.Contains("/tap-trung?", js, StringComparison.Ordinal);
        Assert.Contains("taskId: task.id", js, StringComparison.Ordinal);
        Assert.Contains("data-task-focus", js, StringComparison.Ordinal);
        Assert.DoesNotContain("innerHTML", js, StringComparison.Ordinal);
    }

    private sealed record FixedClock(DateTime UtcNow) : IClock;

    private static async Task<Guid> ListId(HttpClient client, string cookie) =>
        (await Request(client, HttpMethod.Get, "/api/task-lists", cookie, HttpStatusCode.OK))[0].GetProperty("id").GetGuid();

    private static Task<JsonElement> Create(HttpClient client, string cookie, object input) =>
        Request(client, HttpMethod.Post, "/api/tasks", cookie, HttpStatusCode.Created, input);

    private static async Task<JsonElement> Request(HttpClient client, HttpMethod method, string url, string cookie,
        HttpStatusCode expected, object? body = null)
    {
        using var response = await TestSupport.SendAsync(client, method, url, cookie, body is null ? null : JsonSerializer.Serialize(body));
        Assert.Equal(expected, response.StatusCode);
        return expected == HttpStatusCode.NoContent ? default : await TestSupport.ReadJsonAsync(response);
    }
}

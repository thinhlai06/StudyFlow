using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using StudyFlow.Domain.Modules.Calendar;
using StudyFlow.Domain.Modules.Tasks;

namespace StudyFlow.Integration.Tests.Plans;

public sealed class PlansApiTests(PostgresDatabaseFixture db) : IClassFixture<PostgresDatabaseFixture>
{
    [Fact]
    public async Task Ac02_Ac03_Ac06_CrudLifecycleAndValidation()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);
        var cookie = await TestSupport.OpenNewSpaceAsync(client);

        var subject = await SendJsonAsync(client, HttpMethod.Post, "/api/subjects", cookie, HttpStatusCode.Created,
            new { name = "Toán học", colorHex = "#2563EB" });
        var subjectId = subject.GetProperty("id").GetGuid();

        var bad = await SendJsonAsync(client, HttpMethod.Post, "/api/plans", cookie, HttpStatusCode.BadRequest,
            new { name = " ", startDate = "2026-12-20", endDate = "2026-12-10", colorHex = "#123456", subjectId = Guid.NewGuid() });
        foreach (var key in new[] { "name", "endDate", "colorHex", "subjectId" })
        {
            Assert.True(bad.GetProperty("errors").TryGetProperty(key, out _));
        }

        using var createRes = await TestSupport.SendAsync(client, HttpMethod.Post, "/api/plans", cookie,
            JsonSerializer.Serialize(new
            {
                name = "Ôn thi giữa kỳ",
                goal = "Hoàn thành 4 đề mẫu",
                startDate = "2026-12-15",
                endDate = "2026-12-20",
                colorHex = "#2563eb",
                subjectId,
            }));
        Assert.Equal(HttpStatusCode.Created, createRes.StatusCode);
        Assert.NotNull(createRes.Headers.Location);
        var created = await TestSupport.ReadJsonAsync(createRes);
        var planId = created.GetProperty("id").GetGuid();
        Assert.Equal("Ôn thi giữa kỳ", created.GetProperty("name").GetString());
        Assert.Equal("#2563EB", created.GetProperty("colorHex").GetString());

        var fetched = await SendJsonAsync(client, HttpMethod.Get, $"/api/plans/{planId}", cookie, HttpStatusCode.OK);
        Assert.Equal("Hoàn thành 4 đề mẫu", fetched.GetProperty("goal").GetString());

        var updated = await SendJsonAsync(client, HttpMethod.Put, $"/api/plans/{planId}", cookie, HttpStatusCode.OK,
            new { name = "Ôn thi cuối kỳ", goal = (string?)null, startDate = "2026-12-16", endDate = "2026-12-22", colorHex = "#059669", subjectId = (Guid?)null });
        Assert.Equal("Ôn thi cuối kỳ", updated.GetProperty("name").GetString());
        Assert.Equal(JsonValueKind.Null, updated.GetProperty("goal").ValueKind);
        Assert.Equal("#059669", updated.GetProperty("colorHex").GetString());

        await SendJsonAsync(client, HttpMethod.Delete, $"/api/plans/{planId}?tasks=invalid", cookie, HttpStatusCode.BadRequest);
        await SendAsync(client, HttpMethod.Delete, $"/api/plans/{planId}", cookie, HttpStatusCode.NoContent);
        await SendAsync(client, HttpMethod.Get, $"/api/plans/{planId}", cookie, HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Ac04_Ac05_Ac07_Ac09_ProgressUpdatesWithTasks_AndDeleteKeepOrDeletePreservesEvents()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);
        var cookie = await TestSupport.OpenNewSpaceAsync(client);
        var ownerId = Guid.ParseExact(cookie, "N");

        var lists = await SendJsonAsync(client, HttpMethod.Get, "/api/task-lists", cookie, HttpStatusCode.OK);
        var listId = lists[0].GetProperty("id").GetGuid();

        var planKeep = await SendJsonAsync(client, HttpMethod.Post, "/api/plans", cookie, HttpStatusCode.Created,
            new { name = "Kế hoạch giữ việc", startDate = "2025-01-01", endDate = "2025-01-10", colorHex = "#2563EB" });
        var planKeepId = planKeep.GetProperty("id").GetGuid();

        var taskIds = new List<Guid>();
        for (var i = 0; i < 4; i++)
        {
            var t = await SendJsonAsync(client, HttpMethod.Post, "/api/tasks", cookie, HttpStatusCode.Created,
                new { listId, title = $"Việc {i}", planId = planKeepId });
            taskIds.Add(t.GetProperty("id").GetGuid());
        }

        for (var i = 0; i < 3; i++)
        {
            await SendAsync(client, HttpMethod.Patch, $"/api/tasks/{taskIds[i]}/toggle", cookie, HttpStatusCode.OK);
        }

        var partial = await SendJsonAsync(client, HttpMethod.Get, $"/api/plans/{planKeepId}", cookie, HttpStatusCode.OK);
        Assert.Equal(3, partial.GetProperty("progress").GetProperty("done").GetInt32());
        Assert.Equal(4, partial.GetProperty("progress").GetProperty("total").GetInt32());
        Assert.Equal(75, partial.GetProperty("progress").GetProperty("percent").GetInt32());
        Assert.True(partial.GetProperty("overdue").GetBoolean());

        await SendAsync(client, HttpMethod.Patch, $"/api/tasks/{taskIds[3]}/toggle", cookie, HttpStatusCode.OK);
        var completed = await SendJsonAsync(client, HttpMethod.Get, $"/api/plans/{planKeepId}", cookie, HttpStatusCode.OK);
        Assert.Equal(100, completed.GetProperty("progress").GetProperty("percent").GetInt32());
        Assert.False(completed.GetProperty("overdue").GetBoolean());

        var filteredTasks = await SendJsonAsync(client, HttpMethod.Get, $"/api/tasks?planId={planKeepId}", cookie, HttpStatusCode.OK);
        Assert.Equal(4, filteredTasks.GetProperty("totalItems").GetInt32());

        await SendAsync(client, HttpMethod.Delete, $"/api/plans/{planKeepId}?tasks=keep", cookie, HttpStatusCode.NoContent);
        await using (var ctx = db.CreateContext(ownerId))
        {
            var keptTasks = await ctx.Set<StudyTask>().Where(t => taskIds.Contains(t.Id)).ToListAsync();
            Assert.Equal(4, keptTasks.Count);
            Assert.All(keptTasks, t => Assert.Null(t.PlanId));
        }

        var planDel = await SendJsonAsync(client, HttpMethod.Post, "/api/plans", cookie, HttpStatusCode.Created,
            new { name = "Kế hoạch xóa việc", startDate = "2026-12-15", endDate = "2026-12-20", colorHex = "#DC2626" });
        var planDelId = planDel.GetProperty("id").GetGuid();
        var delTask = await SendJsonAsync(client, HttpMethod.Post, "/api/tasks", cookie, HttpStatusCode.Created,
            new { listId, title = "Sẽ bị xóa", planId = planDelId });
        var delTaskId = delTask.GetProperty("id").GetGuid();

        var calEvent = CalendarEvent.Create("Buổi học", new DateTime(2026, 12, 16, 1, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 12, 16, 2, 0, 0, DateTimeKind.Utc));
        await using (var ctx = db.CreateContext(ownerId))
        {
            ctx.Add(calEvent);
            ctx.Entry(calEvent).Property(e => e.PlanId).CurrentValue = planDelId;
            await ctx.SaveChangesAsync();
        }

        await SendAsync(client, HttpMethod.Delete, $"/api/plans/{planDelId}?tasks=delete", cookie, HttpStatusCode.NoContent);
        await using (var ctx = db.CreateContext(ownerId))
        {
            Assert.False(await ctx.Set<StudyTask>().AnyAsync(t => t.Id == delTaskId));
            var preservedEvent = await ctx.Set<CalendarEvent>().SingleAsync(e => e.Id == calEvent.Id);
            Assert.Null(preservedEvent.PlanId);
        }
    }

    [Fact]
    public async Task Ac10_TwoAnonymousSpaces_AreIsolatedForPlansAndTaskLinks()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);
        var spaceA = await TestSupport.OpenNewSpaceAsync(client);
        var spaceB = await TestSupport.OpenNewSpaceAsync(client);

        var subjectA = await SendJsonAsync(client, HttpMethod.Post, "/api/subjects", spaceA, HttpStatusCode.Created,
            new { name = "Môn A", colorHex = "#2563EB" });
        var subjectAId = subjectA.GetProperty("id").GetGuid();

        var planA = await SendJsonAsync(client, HttpMethod.Post, "/api/plans", spaceA, HttpStatusCode.Created,
            new { name = "Plan riêng A", startDate = "2026-12-15", endDate = "2026-12-20", colorHex = "#2563EB", subjectId = subjectAId });
        var planAId = planA.GetProperty("id").GetGuid();

        var listB = await SendJsonAsync(client, HttpMethod.Get, "/api/plans", spaceB, HttpStatusCode.OK);
        Assert.Empty(listB.EnumerateArray());

        await SendAsync(client, HttpMethod.Get, $"/api/plans/{planAId}", spaceB, HttpStatusCode.NotFound);
        await SendJsonAsync(client, HttpMethod.Put, $"/api/plans/{planAId}", spaceB, HttpStatusCode.NotFound,
            new { name = "Trộm", startDate = "2026-12-15", endDate = "2026-12-20", colorHex = "#2563EB" });
        await SendAsync(client, HttpMethod.Delete, $"/api/plans/{planAId}?tasks=delete", spaceB, HttpStatusCode.NotFound);

        await SendJsonAsync(client, HttpMethod.Post, "/api/plans", spaceB, HttpStatusCode.BadRequest,
            new { name = "Dùng môn A", startDate = "2026-12-15", endDate = "2026-12-20", colorHex = "#2563EB", subjectId = subjectAId });

        var taskListsB = await SendJsonAsync(client, HttpMethod.Get, "/api/task-lists", spaceB, HttpStatusCode.OK);
        var listBId = taskListsB[0].GetProperty("id").GetGuid();
        await SendJsonAsync(client, HttpMethod.Post, "/api/tasks", spaceB, HttpStatusCode.BadRequest,
            new { listId = listBId, title = "Gắn plan A", planId = planAId });

        var stillA = await SendJsonAsync(client, HttpMethod.Get, $"/api/plans/{planAId}", spaceA, HttpStatusCode.OK);
        Assert.Equal("Plan riêng A", stillA.GetProperty("name").GetString());
    }

    private static async Task SendAsync(HttpClient client, HttpMethod method, string url, string cookie, HttpStatusCode expected)
    {
        using var res = await TestSupport.SendAsync(client, method, url, cookie);
        Assert.Equal(expected, res.StatusCode);
    }

    private static async Task<JsonElement> SendJsonAsync(HttpClient client, HttpMethod method, string url, string cookie, HttpStatusCode expected, object? body = null)
    {
        using var res = await TestSupport.SendAsync(client, method, url, cookie, body is null ? null : JsonSerializer.Serialize(body));
        Assert.Equal(expected, res.StatusCode);
        return await TestSupport.ReadJsonAsync(res);
    }
}

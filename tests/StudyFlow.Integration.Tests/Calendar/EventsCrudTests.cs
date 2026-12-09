using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using StudyFlow.Domain.Modules.Calendar;
using StudyFlow.Domain.Modules.Subjects;

namespace StudyFlow.Integration.Tests.Calendar;

/// <summary>US-12a AC 2, 3, 4, 5, 6, 7, 8, 11, 13: vong doi CRUD, luu UTC, tran 2.000, xoa mon giu su kien.</summary>
public sealed class EventsCrudTests(PostgresDatabaseFixture db) : IClassFixture<PostgresDatabaseFixture>
{
    private static readonly DateTime Now = new(2026, 12, 7, 8, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task FullCrudLifecycle_StoresUtcInDb_AndNormalizesOffset()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);
        var cookie = await TestSupport.OpenNewSpaceAsync(client);
        var ownerId = Guid.ParseExact(cookie, "N");

        // AC 7: tao su kien 08:00 +07:00 -> luu 01:00:00Z.
        var createBody = JsonSerializer.Serialize(new
        {
            title = "  Ôn giữa kỳ  ",
            startUtc = "2026-12-07T08:00:00+07:00",
            endUtc = "2026-12-07T09:30:00+07:00",
            allDay = false,
            note = "  Chương 3  ",
        });

        using var createRes = await TestSupport.SendAsync(client, HttpMethod.Post, "/api/events", cookie, createBody);
        Assert.Equal(HttpStatusCode.Created, createRes.StatusCode);
        var created = await TestSupport.ReadJsonAsync(createRes);
        var id = created.GetProperty("id").GetGuid();
        Assert.Equal($"/api/events/{id}", createRes.Headers.Location?.AbsolutePath);
        Assert.Equal("Ôn giữa kỳ", created.GetProperty("title").GetString());
        Assert.Equal("2026-12-07T01:00:00Z", created.GetProperty("startUtc").GetString());
        Assert.Equal("2026-12-07T02:30:00Z", created.GetProperty("endUtc").GetString());
        Assert.Equal("Chương 3", created.GetProperty("note").GetString());

        // Kiem tra truc tiep trong DB cot StartUtc la UTC dung 01:00.
        await using (var ctx = db.CreateContext(ownerId, Now))
        {
            var stored = await ctx.Set<CalendarEvent>().SingleAsync(e => e.Id == id);
            Assert.Equal(new DateTime(2026, 12, 7, 1, 0, 0, DateTimeKind.Utc), stored.StartUtc);
            Assert.Equal(DateTimeKind.Utc, stored.StartUtc.Kind);
        }

        // GET /api/events/{id}
        using var getRes = await TestSupport.SendAsync(client, HttpMethod.Get, $"/api/events/{id}", cookie);
        Assert.Equal(HttpStatusCode.OK, getRes.StatusCode);
        Assert.Equal("2026-12-07T01:00:00Z", (await TestSupport.ReadJsonAsync(getRes)).GetProperty("startUtc").GetString());

        // PUT /api/events/{id}: chuyen sang ca ngay (AC 4, 5).
        var updateBody = JsonSerializer.Serialize(new
        {
            title = "Thi học kỳ",
            startUtc = "2026-12-10T00:00:00Z",
            endUtc = "2026-12-12T00:00:00Z",
            allDay = true,
            note = "",
        });
        using var putRes = await TestSupport.SendAsync(client, HttpMethod.Put, $"/api/events/{id}", cookie, updateBody);
        Assert.Equal(HttpStatusCode.OK, putRes.StatusCode);
        var updated = await TestSupport.ReadJsonAsync(putRes);
        Assert.Equal("Thi học kỳ", updated.GetProperty("title").GetString());
        Assert.True(updated.GetProperty("allDay").GetBoolean());
        Assert.Equal(JsonValueKind.Null, updated.GetProperty("note").ValueKind);

        // DELETE /api/events/{id} (AC 6).
        using var delRes = await TestSupport.SendAsync(client, HttpMethod.Delete, $"/api/events/{id}", cookie);
        Assert.Equal(HttpStatusCode.NoContent, delRes.StatusCode);

        using var getAfterDelete = await TestSupport.SendAsync(client, HttpMethod.Get, $"/api/events/{id}", cookie);
        Assert.Equal(HttpStatusCode.NotFound, getAfterDelete.StatusCode);
    }

    [Fact]
    public async Task Limit2000Events_Returns422ProblemDetails()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);
        var cookie = await TestSupport.OpenNewSpaceAsync(client);
        var ownerId = Guid.ParseExact(cookie, "N");

        await using (var ctx = db.CreateContext(ownerId, Now))
        {
            var baseStart = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            var batch = Enumerable.Range(0, 2000)
                .Select(i => CalendarEvent.Create($"Sự kiện {i}", baseStart.AddHours(i), baseStart.AddHours(i + 1)))
                .ToList();
            ctx.Set<CalendarEvent>().AddRange(batch);
            await ctx.SaveChangesAsync();
        }

        var extraBody = JsonSerializer.Serialize(new
        {
            title = "Vượt trần",
            startUtc = "2026-12-07T01:00:00Z",
            endUtc = "2026-12-07T02:00:00Z",
            allDay = false,
        });

        using var res = await TestSupport.SendAsync(client, HttpMethod.Post, "/api/events", cookie, extraBody);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, res.StatusCode);
        var problem = await TestSupport.ReadJsonAsync(res);
        Assert.Contains("2.000", problem.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task DeletingSubject_KeepsEventWithNullSubjectId()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);
        var cookie = await TestSupport.OpenNewSpaceAsync(client);
        var ownerId = Guid.ParseExact(cookie, "N");

        Guid subjectId;
        await using (var ctx = db.CreateContext(ownerId, Now))
        {
            var subject = new Subject("Hóa học", "#059669");
            ctx.Set<Subject>().Add(subject);
            await ctx.SaveChangesAsync();
            subjectId = subject.Id;
        }

        var createBody = JsonSerializer.Serialize(new
        {
            title = "Ôn Hóa",
            startUtc = "2026-12-07T01:00:00Z",
            endUtc = "2026-12-07T02:00:00Z",
            allDay = false,
            subjectId,
        });
        using var createRes = await TestSupport.SendAsync(client, HttpMethod.Post, "/api/events", cookie, createBody);
        Assert.Equal(HttpStatusCode.Created, createRes.StatusCode);
        var eventId = (await TestSupport.ReadJsonAsync(createRes)).GetProperty("id").GetGuid();

        using var delSubject = await TestSupport.SendAsync(client, HttpMethod.Delete, $"/api/subjects/{subjectId}", cookie);
        Assert.Equal(HttpStatusCode.NoContent, delSubject.StatusCode);

        using var getEvent = await TestSupport.SendAsync(client, HttpMethod.Get, $"/api/events/{eventId}", cookie);
        Assert.Equal(HttpStatusCode.OK, getEvent.StatusCode);
        var ev = await TestSupport.ReadJsonAsync(getEvent);
        Assert.Equal("Ôn Hóa", ev.GetProperty("title").GetString());
        Assert.Equal(JsonValueKind.Null, ev.GetProperty("subjectId").ValueKind);
    }

    [Fact]
    public async Task UnsupportedPlanIdOrRrule_Returns400ProblemDetails()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);
        var cookie = await TestSupport.OpenNewSpaceAsync(client);

        var body = JsonSerializer.Serialize(new
        {
            title = "Có plan và lặp",
            startUtc = "2026-12-07T01:00:00Z",
            endUtc = "2026-12-07T02:00:00Z",
            allDay = false,
            planId = Guid.NewGuid(),
            rrule = "FREQ=WEEKLY;BYDAY=MO;COUNT=4",
        });

        using var res = await TestSupport.SendAsync(client, HttpMethod.Post, "/api/events", cookie, body);
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        var problem = await TestSupport.ReadJsonAsync(res);
        var errors = problem.GetProperty("errors");
        Assert.True(errors.TryGetProperty("planId", out _));
        Assert.True(errors.TryGetProperty("rrule", out _));
    }
}

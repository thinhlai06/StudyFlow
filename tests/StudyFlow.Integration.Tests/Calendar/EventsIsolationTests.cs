using System.Net;
using System.Text.Json;
using StudyFlow.Domain.Modules.Subjects;

namespace StudyFlow.Integration.Tests.Calendar;

/// <summary>US-12a AC 9, 10 (R1): hai khong gian an danh tach biet tren /api/events, ke ca subjectId cua khong gian khac.</summary>
public sealed class EventsIsolationTests(PostgresDatabaseFixture db) : IClassFixture<PostgresDatabaseFixture>
{
    private static readonly DateTime Now = new(2026, 12, 7, 8, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task SpaceB_CannotReadUpdateDeleteSpaceAsEvent_AndCannotSeeItOnCalendar()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);
        var cookieA = await TestSupport.OpenNewSpaceAsync(client);
        var cookieB = await TestSupport.OpenNewSpaceAsync(client);

        var createBody = JsonSerializer.Serialize(new
        {
            title = "Ôn tập của A",
            startUtc = "2026-12-07T01:00:00Z",
            endUtc = "2026-12-07T02:00:00Z",
            allDay = false,
            note = "Riêng tư",
        });

        using var createdResponse = await TestSupport.SendAsync(client, HttpMethod.Post, "/api/events", cookieA, createBody);
        Assert.Equal(HttpStatusCode.Created, createdResponse.StatusCode);
        var created = await TestSupport.ReadJsonAsync(createdResponse);
        var eventId = created.GetProperty("id").GetGuid();

        using var getB = await TestSupport.SendAsync(client, HttpMethod.Get, $"/api/events/{eventId}", cookieB);
        Assert.Equal(HttpStatusCode.NotFound, getB.StatusCode);

        var updateBody = JsonSerializer.Serialize(new
        {
            title = "B phá",
            startUtc = "2026-12-07T03:00:00Z",
            endUtc = "2026-12-07T04:00:00Z",
            allDay = false,
        });
        using var putB = await TestSupport.SendAsync(client, HttpMethod.Put, $"/api/events/{eventId}", cookieB, updateBody);
        Assert.Equal(HttpStatusCode.NotFound, putB.StatusCode);

        using var deleteB = await TestSupport.SendAsync(client, HttpMethod.Delete, $"/api/events/{eventId}", cookieB);
        Assert.Equal(HttpStatusCode.NotFound, deleteB.StatusCode);

        using var calB = await TestSupport.SendAsync(
            client,
            HttpMethod.Get,
            "/api/calendar/events?start=2026-12-01T00:00:00Z&end=2027-01-01T00:00:00Z",
            cookieB);
        Assert.Equal(HttpStatusCode.OK, calB.StatusCode);
        Assert.Equal(0, (await TestSupport.ReadJsonAsync(calB)).GetArrayLength());

        // Du lieu cua A van nguyen ven.
        using var getA = await TestSupport.SendAsync(client, HttpMethod.Get, $"/api/events/{eventId}", cookieA);
        Assert.Equal(HttpStatusCode.OK, getA.StatusCode);
        var afterA = await TestSupport.ReadJsonAsync(getA);
        Assert.Equal("Ôn tập của A", afterA.GetProperty("title").GetString());
    }

    [Fact]
    public async Task SpaceB_UsingSpaceAsSubjectId_Returns400OnSubjectId_WithoutSaving()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);
        var cookieA = await TestSupport.OpenNewSpaceAsync(client);
        var cookieB = await TestSupport.OpenNewSpaceAsync(client);
        var ownerA = Guid.ParseExact(cookieA, "N");

        Guid subjectOfA;
        await using (var asA = db.CreateContext(ownerA, Now))
        {
            var subject = new Subject("Toán của A", "#2563EB");
            asA.Set<Subject>().Add(subject);
            await asA.SaveChangesAsync();
            subjectOfA = subject.Id;
        }

        var createWithForeignSubject = JsonSerializer.Serialize(new
        {
            title = "B gắn môn của A",
            startUtc = "2026-12-07T01:00:00Z",
            endUtc = "2026-12-07T02:00:00Z",
            allDay = false,
            subjectId = subjectOfA,
        });

        using var postB = await TestSupport.SendAsync(client, HttpMethod.Post, "/api/events", cookieB, createWithForeignSubject);
        Assert.Equal(HttpStatusCode.BadRequest, postB.StatusCode);
        var problem = await TestSupport.ReadJsonAsync(postB);
        Assert.True(problem.GetProperty("errors").TryGetProperty("subjectId", out _));

        // B tao su kien hop le roi thu sua sang subjectId cua A -> cung bi 400.
        var validB = JsonSerializer.Serialize(new
        {
            title = "Sự kiện của B",
            startUtc = "2026-12-07T01:00:00Z",
            endUtc = "2026-12-07T02:00:00Z",
            allDay = false,
        });
        using var createdB = await TestSupport.SendAsync(client, HttpMethod.Post, "/api/events", cookieB, validB);
        Assert.Equal(HttpStatusCode.Created, createdB.StatusCode);
        var eventBId = (await TestSupport.ReadJsonAsync(createdB)).GetProperty("id").GetGuid();

        using var putB = await TestSupport.SendAsync(client, HttpMethod.Put, $"/api/events/{eventBId}", cookieB, createWithForeignSubject);
        Assert.Equal(HttpStatusCode.BadRequest, putB.StatusCode);
        var putProblem = await TestSupport.ReadJsonAsync(putB);
        Assert.True(putProblem.GetProperty("errors").TryGetProperty("subjectId", out _));
    }
}

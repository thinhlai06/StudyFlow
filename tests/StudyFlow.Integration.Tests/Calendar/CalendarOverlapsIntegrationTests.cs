using System.Net;
using System.Text.Json;
using StudyFlow.Domain.Modules.Calendar;

namespace StudyFlow.Integration.Tests.Calendar;

/// <summary>US-12b AC 6, 7 va R1: GET /api/calendar/events tra overlaps dung, keo tach het trung, co lap hai khong gian.</summary>
public sealed class CalendarOverlapsIntegrationTests(PostgresDatabaseFixture db) : IClassFixture<PostgresDatabaseFixture>
{
    private static readonly DateTime Now = new(2026, 12, 7, 8, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Ac6_And_Ac7_OverlappingTimedEvents_AreMarked_TouchingAndAllDayAreNot_AndMovingClearsOverlap()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);
        var cookie = await TestSupport.OpenNewSpaceAsync(client);
        var ownerId = Guid.ParseExact(cookie, "N");

        Guid firstId;
        Guid secondId;
        Guid touchingId;
        Guid allDayId;

        await using (var ctx = db.CreateContext(ownerId, Now))
        {
            var first = CalendarEvent.Create(
                "Toán",
                new DateTime(2026, 12, 7, 8, 0, 0, DateTimeKind.Utc),
                new DateTime(2026, 12, 7, 9, 0, 0, DateTimeKind.Utc));
            var second = CalendarEvent.Create(
                "Lý",
                new DateTime(2026, 12, 7, 8, 30, 0, DateTimeKind.Utc),
                new DateTime(2026, 12, 7, 10, 0, 0, DateTimeKind.Utc));
            var touching = CalendarEvent.Create(
                "Hóa",
                new DateTime(2026, 12, 7, 10, 0, 0, DateTimeKind.Utc),
                new DateTime(2026, 12, 7, 11, 0, 0, DateTimeKind.Utc));
            var allDay = CalendarEvent.Create(
                "Thi thử",
                new DateTime(2026, 12, 7, 0, 0, 0, DateTimeKind.Utc),
                new DateTime(2026, 12, 8, 0, 0, 0, DateTimeKind.Utc),
                allDay: true);

            ctx.Set<CalendarEvent>().AddRange(first, second, touching, allDay);
            await ctx.SaveChangesAsync();

            firstId = first.Id;
            secondId = second.Id;
            touchingId = touching.Id;
            allDayId = allDay.Id;
        }

        const string rangeUrl = "/api/calendar/events?start=2026-12-01T00:00:00Z&end=2027-01-01T00:00:00Z";
        using (var res = await TestSupport.SendAsync(client, HttpMethod.Get, rangeUrl, cookie))
        {
            Assert.Equal(HttpStatusCode.OK, res.StatusCode);
            var items = (await TestSupport.ReadJsonAsync(res))
                .EnumerateArray()
                .ToDictionary(x => x.GetProperty("eventId").GetGuid(), x => x.GetProperty("overlaps").GetBoolean());

            Assert.True(items[firstId]);
            Assert.True(items[secondId]);
            Assert.False(items[touchingId]);
            Assert.False(items[allDayId]);
        }

        // AC 7: doi su kien thu hai sang 09:00-10:00 (chi cham mep voi Toan va Hoa) -> ca ba deu het trung.
        var moveBody = JsonSerializer.Serialize(new
        {
            title = "Lý",
            startUtc = "2026-12-07T09:00:00Z",
            endUtc = "2026-12-07T10:00:00Z",
            allDay = false,
        });

        using (var putRes = await TestSupport.SendAsync(client, HttpMethod.Put, $"/api/events/{secondId}", cookie, moveBody))
        {
            Assert.Equal(HttpStatusCode.OK, putRes.StatusCode);
        }

        using (var afterRes = await TestSupport.SendAsync(client, HttpMethod.Get, rangeUrl, cookie))
        {
            Assert.Equal(HttpStatusCode.OK, afterRes.StatusCode);
            var items = (await TestSupport.ReadJsonAsync(afterRes))
                .EnumerateArray()
                .ToDictionary(x => x.GetProperty("eventId").GetGuid(), x => x.GetProperty("overlaps").GetBoolean());

            Assert.False(items[firstId]);
            Assert.False(items[secondId]);
            Assert.False(items[touchingId]);
            Assert.False(items[allDayId]);
        }
    }

    [Fact]
    public async Task R1_EventsInDifferentAnonymousSpaces_DoNotCauseOverlapInEachOther()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);
        var cookieA = await TestSupport.OpenNewSpaceAsync(client);
        var cookieB = await TestSupport.OpenNewSpaceAsync(client);
        var ownerA = Guid.ParseExact(cookieA, "N");
        var ownerB = Guid.ParseExact(cookieB, "N");

        await using (var asA = db.CreateContext(ownerA, Now))
        {
            asA.Set<CalendarEvent>().Add(CalendarEvent.Create(
                "Toán của A",
                new DateTime(2026, 12, 7, 8, 0, 0, DateTimeKind.Utc),
                new DateTime(2026, 12, 7, 9, 30, 0, DateTimeKind.Utc)));
            await asA.SaveChangesAsync();
        }

        await using (var asB = db.CreateContext(ownerB, Now))
        {
            asB.Set<CalendarEvent>().Add(CalendarEvent.Create(
                "Lý của B",
                new DateTime(2026, 12, 7, 8, 30, 0, DateTimeKind.Utc),
                new DateTime(2026, 12, 7, 10, 0, 0, DateTimeKind.Utc)));
            await asB.SaveChangesAsync();
        }

        const string rangeUrl = "/api/calendar/events?start=2026-12-01T00:00:00Z&end=2027-01-01T00:00:00Z";

        using var resA = await TestSupport.SendAsync(client, HttpMethod.Get, rangeUrl, cookieA);
        var itemA = Assert.Single((await TestSupport.ReadJsonAsync(resA)).EnumerateArray());
        Assert.False(itemA.GetProperty("overlaps").GetBoolean());

        using var resB = await TestSupport.SendAsync(client, HttpMethod.Get, rangeUrl, cookieB);
        var itemB = Assert.Single((await TestSupport.ReadJsonAsync(resB)).EnumerateArray());
        Assert.False(itemB.GetProperty("overlaps").GetBoolean());
    }
}

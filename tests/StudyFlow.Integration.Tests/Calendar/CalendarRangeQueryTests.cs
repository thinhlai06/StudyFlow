using System.Diagnostics;
using System.Net;
using StudyFlow.Domain.Modules.Calendar;

namespace StudyFlow.Integration.Tests.Calendar;

/// <summary>US-11 AC 3, 4, 8, 11: loc theo khoang, su kien ca ngay, hieu nang 500 su kien duoi 1 giay, 400 ProblemDetails.</summary>
public sealed class CalendarRangeQueryTests(PostgresDatabaseFixture db) : IClassFixture<PostgresDatabaseFixture>
{
    private static readonly DateTime Now = new(2026, 12, 7, 8, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task AllDayEvent_ReturnsFloatingUtcMidnight()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);
        var cookie = await TestSupport.OpenNewSpaceAsync(client);
        var ownerId = Guid.ParseExact(cookie, "N");

        await using (var ctx = db.CreateContext(ownerId, Now))
        {
            ctx.Set<CalendarEvent>().Add(new CalendarEvent(
                "Nộp bài cuối tuần",
                new DateTime(2026, 12, 7, 0, 0, 0, DateTimeKind.Utc),
                new DateTime(2026, 12, 8, 0, 0, 0, DateTimeKind.Utc),
                allDay: true));
            await ctx.SaveChangesAsync();
        }

        const string url = "/api/calendar/events?start=2026-12-01T00:00:00Z&end=2027-01-01T00:00:00Z";
        using var response = await TestSupport.SendAsync(client, HttpMethod.Get, url, cookie);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var list = await TestSupport.ReadJsonAsync(response);
        var item = Assert.Single(list.EnumerateArray());
        Assert.True(item.GetProperty("allDay").GetBoolean());
        Assert.Equal("2026-12-07T00:00:00Z", item.GetProperty("startUtc").GetString());
        Assert.Equal("2026-12-08T00:00:00Z", item.GetProperty("endUtc").GetString());
    }

    [Fact]
    public async Task EventsOutsideRange_AreExcluded_AndInsideEventsAreSorted()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);
        var cookie = await TestSupport.OpenNewSpaceAsync(client);
        var ownerId = Guid.ParseExact(cookie, "N");

        var rangeStart = new DateTime(2026, 12, 7, 0, 0, 0, DateTimeKind.Utc);
        var rangeEnd = new DateTime(2026, 12, 14, 0, 0, 0, DateTimeKind.Utc);

        await using (var ctx = db.CreateContext(ownerId, Now))
        {
            ctx.Set<CalendarEvent>().AddRange(
                new CalendarEvent("Ket thuc dung dau khoang", rangeStart.AddHours(-2), rangeStart),
                new CalendarEvent("Bat dau dung cuoi khoang", rangeEnd, rangeEnd.AddHours(1)),
                new CalendarEvent("Ngoai khoang truoc", rangeStart.AddDays(-5), rangeStart.AddDays(-4)),
                new CalendarEvent("Do dai 0 o cuoi khoang", rangeEnd, rangeEnd),
                new CalendarEvent("Trong khoang muon", new DateTime(2026, 12, 10, 9, 0, 0, DateTimeKind.Utc), new DateTime(2026, 12, 10, 10, 0, 0, DateTimeKind.Utc)),
                new CalendarEvent("Do dai 0 o dau khoang", rangeStart, rangeStart),
                new CalendarEvent("Cat qua dau khoang", rangeStart.AddHours(-1), rangeStart.AddHours(1)));
            await ctx.SaveChangesAsync();
        }

        const string url = "/api/calendar/events?start=2026-12-07T00:00:00Z&end=2026-12-14T00:00:00Z";
        using var response = await TestSupport.SendAsync(client, HttpMethod.Get, url, cookie);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var list = await TestSupport.ReadJsonAsync(response);
        var titles = list.EnumerateArray().Select(x => x.GetProperty("title").GetString()!).ToArray();

        Assert.Equal(["Cat qua dau khoang", "Do dai 0 o dau khoang", "Trong khoang muon"], titles);
    }

    [Fact]
    public async Task FiveHundredEventsInOneMonth_ReturnsUnderOneSecond()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);
        var cookie = await TestSupport.OpenNewSpaceAsync(client);
        var ownerId = Guid.ParseExact(cookie, "N");

        await using (var ctx = db.CreateContext(ownerId, Now))
        {
            var baseUtc = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);
            for (var i = 0; i < 500; i++)
            {
                var start = baseUtc.AddHours(i % (30 * 24));
                ctx.Set<CalendarEvent>().Add(new CalendarEvent($"Lịch {i + 1}", start, start.AddMinutes(45)));
            }

            await ctx.SaveChangesAsync();
        }

        const string url = "/api/calendar/events?start=2026-12-01T00:00:00Z&end=2027-01-01T00:00:00Z";

        // Goi lam nong pipeline MVC/EF truoc khi do thoi gian truy van.
        using (var warmup = await TestSupport.SendAsync(client, HttpMethod.Get, url, cookie))
        {
            Assert.Equal(HttpStatusCode.OK, warmup.StatusCode);
        }

        var sw = Stopwatch.StartNew();
        using var response = await TestSupport.SendAsync(client, HttpMethod.Get, url, cookie);
        var list = await TestSupport.ReadJsonAsync(response);
        sw.Stop();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(500, list.GetArrayLength());
        Assert.True(sw.Elapsed < TimeSpan.FromSeconds(1), $"API mat {sw.ElapsedMilliseconds}ms (> 1000ms).");
    }

    [Theory]
    [InlineData("/api/calendar/events")]
    [InlineData("/api/calendar/events?start=2026-12-01T00:00:00Z")]
    [InlineData("/api/calendar/events?end=2026-12-31T00:00:00Z")]
    [InlineData("/api/calendar/events?start=khong-hop-le&end=2026-12-31T00:00:00Z")]
    [InlineData("/api/calendar/events?start=2026-12-01T07:00:00%2B07:00&end=2026-12-31T00:00:00Z")]
    [InlineData("/api/calendar/events?start=2026-12-01T00:00:00&end=2026-12-31T00:00:00Z")]
    [InlineData("/api/calendar/events?start=2026-12-10T00:00:00Z&end=2026-12-10T00:00:00Z")]
    [InlineData("/api/calendar/events?start=2026-12-10T00:00:00Z&end=2026-12-01T00:00:00Z")]
    [InlineData("/api/calendar/events?start=2026-01-01T00:00:00Z&end=2027-02-06T00:00:01Z")]
    public async Task InvalidRangeParameters_Returns400ProblemDetails(string url)
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);
        var cookie = await TestSupport.OpenNewSpaceAsync(client);

        using var response = await TestSupport.SendAsync(client, HttpMethod.Get, url, cookie);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await TestSupport.ReadJsonAsync(response);
        Assert.Equal(400, problem.GetProperty("status").GetInt32());
    }
}

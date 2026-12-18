using System.Net;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using StudyFlow.Application.Modules.Platform.Ports;

namespace StudyFlow.Integration.Tests.Calendar;

/// <summary>US-14 AC 1-7: lap lich hang tuan (luu, mo rong 3 che do xem, DST, 400, trung gio theo occurrence, sua/xoa ca chuoi, TodayEvents, co lap R1).</summary>
public sealed class CalendarRecurrenceIntegrationTests(PostgresDatabaseFixture db) : IClassFixture<PostgresDatabaseFixture>
{
    [Fact]
    public async Task Ac1_Ac4_Ac5_CreateExpandOverlapUpdateAndDeleteRecurringSeries()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);
        var cookie = await TestSupport.OpenNewSpaceAsync(client);

        // AC 1: tao su kien lap T2, T4 tu 07/12/2026 den 16/12/2026 (08:00-09:00 HCM = 01:00-02:00Z).
        var createBody = JsonSerializer.Serialize(new
        {
            title = "Toán đại số",
            startUtc = "2026-12-07T01:00:00Z",
            endUtc = "2026-12-07T02:00:00Z",
            allDay = false,
            rrule = "FREQ=WEEKLY;BYDAY=MO,WE;UNTIL=20261216T235959Z",
        });

        using var createRes = await TestSupport.SendAsync(client, HttpMethod.Post, "/api/events", cookie, createBody);
        Assert.Equal(HttpStatusCode.Created, createRes.StatusCode);
        var created = await TestSupport.ReadJsonAsync(createRes);
        var seriesId = created.GetProperty("id").GetGuid();
        Assert.Equal("FREQ=WEEKLY;BYDAY=MO,WE;UNTIL=20261216T235959Z", created.GetProperty("rrule").GetString());

        // AC 4: them su kien don trung gio duy nhat vao T2 tuan 2 (14/12/2026 01:30-02:30Z).
        var singleBody = JsonSerializer.Serialize(new
        {
            title = "Họp nhóm",
            startUtc = "2026-12-14T01:30:00Z",
            endUtc = "2026-12-14T02:30:00Z",
            allDay = false,
        });
        using var singleRes = await TestSupport.SendAsync(client, HttpMethod.Post, "/api/events", cookie, singleBody);
        Assert.Equal(HttpStatusCode.Created, singleRes.StatusCode);
        var singleId = (await TestSupport.ReadJsonAsync(singleRes)).GetProperty("id").GetGuid();

        // Month view: 4 recurring + 1 single = 5.
        using (var monthRes = await TestSupport.SendAsync(client, HttpMethod.Get, "/api/calendar/events?start=2026-12-01T00:00:00Z&end=2027-01-01T00:00:00Z", cookie))
        {
            Assert.Equal(HttpStatusCode.OK, monthRes.StatusCode);
            var items = (await TestSupport.ReadJsonAsync(monthRes)).EnumerateArray().ToList();
            var seriesItems = items.Where(x => x.GetProperty("eventId").GetGuid() == seriesId).ToList();
            Assert.Equal(4, seriesItems.Count);
            Assert.All(seriesItems, x =>
            {
                Assert.True(x.GetProperty("recurring").GetBoolean());
                Assert.Equal("FREQ=WEEKLY;BYDAY=MO,WE;UNTIL=20261216T235959Z", x.GetProperty("rrule").GetString());
            });

            Assert.False(seriesItems[0].GetProperty("overlaps").GetBoolean()); // Dec 7
            Assert.False(seriesItems[1].GetProperty("overlaps").GetBoolean()); // Dec 9
            Assert.True(seriesItems[2].GetProperty("overlaps").GetBoolean());  // Dec 14
            Assert.False(seriesItems[3].GetProperty("overlaps").GetBoolean()); // Dec 16
            Assert.True(items.Single(x => x.GetProperty("eventId").GetGuid() == singleId).GetProperty("overlaps").GetBoolean());
        }

        // Week 2 view: 2 recurring (Dec 14, Dec 16) + 1 single = 3.
        using (var weekRes = await TestSupport.SendAsync(client, HttpMethod.Get, "/api/calendar/events?start=2026-12-14T00:00:00Z&end=2026-12-21T00:00:00Z", cookie))
        {
            Assert.Equal(HttpStatusCode.OK, weekRes.StatusCode);
            Assert.Equal(3, (await TestSupport.ReadJsonAsync(weekRes)).GetArrayLength());
        }

        // Day view (Dec 9): 1 recurring.
        using (var dayRes = await TestSupport.SendAsync(client, HttpMethod.Get, "/api/calendar/events?start=2026-12-09T00:00:00Z&end=2026-12-10T00:00:00Z", cookie))
        {
            Assert.Equal(HttpStatusCode.OK, dayRes.StatusCode);
            Assert.Equal(1, (await TestSupport.ReadJsonAsync(dayRes)).GetArrayLength());
        }

        // AC 5: PUT doi tieu de ap dung ca chuoi.
        var updateTitleBody = JsonSerializer.Serialize(new
        {
            title = "Toán nâng cao",
            startUtc = "2026-12-07T01:00:00Z",
            endUtc = "2026-12-07T02:00:00Z",
            allDay = false,
            rrule = "FREQ=WEEKLY;BYDAY=MO,WE;UNTIL=20261216T235959Z",
        });
        using (var putRes = await TestSupport.SendAsync(client, HttpMethod.Put, $"/api/events/{seriesId}", cookie, updateTitleBody))
        {
            Assert.Equal(HttpStatusCode.OK, putRes.StatusCode);
        }

        // AC 5: PUT bo lap (rrule = null) -> chi con 1 lan xuat hien.
        var clearRruleBody = JsonSerializer.Serialize(new
        {
            title = "Toán đơn lẻ",
            startUtc = "2026-12-07T01:00:00Z",
            endUtc = "2026-12-07T02:00:00Z",
            allDay = false,
            rrule = (string?)null,
        });
        using (var clearRes = await TestSupport.SendAsync(client, HttpMethod.Put, $"/api/events/{seriesId}", cookie, clearRruleBody))
        {
            Assert.Equal(HttpStatusCode.OK, clearRes.StatusCode);
        }

        using (var afterClear = await TestSupport.SendAsync(client, HttpMethod.Get, "/api/calendar/events?start=2026-12-01T00:00:00Z&end=2027-01-01T00:00:00Z", cookie))
        {
            var items = (await TestSupport.ReadJsonAsync(afterClear)).EnumerateArray()
                .Where(x => x.GetProperty("eventId").GetGuid() == seriesId).ToList();
            var singleOcc = Assert.Single(items);
            Assert.False(singleOcc.GetProperty("recurring").GetBoolean());
            Assert.Equal("Toán đơn lẻ", singleOcc.GetProperty("title").GetString());
        }

        // AC 5: DELETE xoa toan bo chuoi.
        using (var delRes = await TestSupport.SendAsync(client, HttpMethod.Delete, $"/api/events/{seriesId}", cookie))
        {
            Assert.Equal(HttpStatusCode.NoContent, delRes.StatusCode);
        }

        using (var afterDel = await TestSupport.SendAsync(client, HttpMethod.Get, "/api/calendar/events?start=2026-12-01T00:00:00Z&end=2027-01-01T00:00:00Z", cookie))
        {
            var items = (await TestSupport.ReadJsonAsync(afterDel)).EnumerateArray().ToList();
            Assert.DoesNotContain(items, x => x.GetProperty("eventId").GetGuid() == seriesId);
        }
    }

    [Fact]
    public async Task Ac2_DstTransitionInNewYork_Keeps0900LocalTime()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);
        var cookie = await TestSupport.OpenNewSpaceAsync(client);

        var tzBody = JsonSerializer.Serialize(new { timeZone = "America/New_York" });
        using var tzRes = await TestSupport.SendAsync(client, HttpMethod.Patch, "/api/settings", cookie, tzBody);
        Assert.Equal(HttpStatusCode.OK, tzRes.StatusCode);

        var createBody = JsonSerializer.Serialize(new
        {
            title = "NY Class",
            startUtc = "2026-03-02T14:00:00Z", // Mon 09:00 EST
            endUtc = "2026-03-02T15:00:00Z",
            allDay = false,
            rrule = "FREQ=WEEKLY;BYDAY=MO;COUNT=3",
        });
        using var createRes = await TestSupport.SendAsync(client, HttpMethod.Post, "/api/events", cookie, createBody);
        Assert.Equal(HttpStatusCode.Created, createRes.StatusCode);

        using var calRes = await TestSupport.SendAsync(client, HttpMethod.Get, "/api/calendar/events?start=2026-03-01T00:00:00Z&end=2026-04-01T00:00:00Z", cookie);
        Assert.Equal(HttpStatusCode.OK, calRes.StatusCode);
        var starts = (await TestSupport.ReadJsonAsync(calRes)).EnumerateArray()
            .Select(x => x.GetProperty("startUtc").GetString()!)
            .ToArray();

        Assert.Equal(["2026-03-02T14:00:00Z", "2026-03-09T13:00:00Z", "2026-03-16T13:00:00Z"], starts);
    }

    [Theory]
    [InlineData("FREQ=DAILY;BYDAY=MO;COUNT=2")]
    [InlineData("FREQ=WEEKLY;COUNT=2")]
    [InlineData("FREQ=WEEKLY;BYDAY=MO")]
    [InlineData("FREQ=WEEKLY;BYDAY=MO;COUNT=2;UNTIL=20261231T235959Z")]
    [InlineData("FREQ=WEEKLY;BYDAY=MO;COUNT=201")]
    [InlineData("FREQ=WEEKLY;BYDAY=MO;UNTIL=20261206T235959Z")]
    [InlineData("FREQ=WEEKLY;BYDAY=MO;UNTIL=20290101T235959Z")]
    public async Task Ac3_InvalidRruleOnPostAndPut_Returns400ProblemDetailsOnRrule(string badRrule)
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);
        var cookie = await TestSupport.OpenNewSpaceAsync(client);

        var postBody = JsonSerializer.Serialize(new
        {
            title = "Bad",
            startUtc = "2026-12-07T01:00:00Z",
            endUtc = "2026-12-07T02:00:00Z",
            allDay = false,
            rrule = badRrule,
        });
        using var postRes = await TestSupport.SendAsync(client, HttpMethod.Post, "/api/events", cookie, postBody);
        Assert.Equal(HttpStatusCode.BadRequest, postRes.StatusCode);
        Assert.Equal("application/problem+json", postRes.Content.Headers.ContentType?.MediaType);
        var postProblem = await TestSupport.ReadJsonAsync(postRes);
        Assert.True(postProblem.GetProperty("errors").TryGetProperty("rrule", out _));

        // Create valid then PUT bad rrule -> 400.
        var validBody = JsonSerializer.Serialize(new
        {
            title = "Good",
            startUtc = "2026-12-07T01:00:00Z",
            endUtc = "2026-12-07T02:00:00Z",
            allDay = false,
        });
        using var createdRes = await TestSupport.SendAsync(client, HttpMethod.Post, "/api/events", cookie, validBody);
        var id = (await TestSupport.ReadJsonAsync(createdRes)).GetProperty("id").GetGuid();

        using var putRes = await TestSupport.SendAsync(client, HttpMethod.Put, $"/api/events/{id}", cookie, postBody);
        Assert.Equal(HttpStatusCode.BadRequest, putRes.StatusCode);
        var putProblem = await TestSupport.ReadJsonAsync(putRes);
        Assert.True(putProblem.GetProperty("errors").TryGetProperty("rrule", out _));
    }

    [Fact]
    public async Task Ac6_And_Ac7_TodayEventsShowsRecurring_AndOtherSpaceIsIsolated()
    {
        var nowUtc = new DateTime(2026, 12, 7, 2, 0, 0, DateTimeKind.Utc); // Mon 2026-12-07 09:00 HCM
        using var factory = new StudyFlowWebFactory(db.ConnectionString).WithWebHostBuilder(builder =>
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IClock>();
                services.AddSingleton<IClock>(new FixedClock(nowUtc));
            }));
        using var client = TestSupport.NewClient(factory);
        var cookieA = await TestSupport.OpenNewSpaceAsync(client);
        var cookieB = await TestSupport.OpenNewSpaceAsync(client);

        // Space A creates recurring event starting previous week Mon 2026-11-30 10:00-11:00 HCM (03:00-04:00Z).
        var body = JsonSerializer.Serialize(new
        {
            title = "Lịch lặp của A",
            startUtc = "2026-11-30T03:00:00Z",
            endUtc = "2026-11-30T04:00:00Z",
            allDay = false,
            rrule = "FREQ=WEEKLY;BYDAY=MO;COUNT=4",
        });
        using var createRes = await TestSupport.SendAsync(client, HttpMethod.Post, "/api/events", cookieA, body);
        Assert.Equal(HttpStatusCode.Created, createRes.StatusCode);
        var idA = (await TestSupport.ReadJsonAsync(createRes)).GetProperty("id").GetGuid();

        // AC 6: Space A sees recurring occurrence on / with repeat icon and local time 10:00.
        using (var todayA = await TestSupport.SendAsync(client, HttpMethod.Get, "/", cookieA))
        {
            var htmlA = await todayA.Content.ReadAsStringAsync();
            Assert.Contains("Lịch lặp của A", htmlA, StringComparison.Ordinal);
            Assert.Contains("10:00", htmlA, StringComparison.Ordinal);
            Assert.Contains("bi-arrow-repeat", htmlA, StringComparison.Ordinal);
        }

        // AC 7 (R1): Space B sees 0 occurrences on calendar, 404 on GET/PUT/DELETE, nothing on /.
        using (var calB = await TestSupport.SendAsync(client, HttpMethod.Get, "/api/calendar/events?start=2026-11-01T00:00:00Z&end=2027-01-01T00:00:00Z", cookieB))
        {
            Assert.Equal(0, (await TestSupport.ReadJsonAsync(calB)).GetArrayLength());
        }

        using (var getB = await TestSupport.SendAsync(client, HttpMethod.Get, $"/api/events/{idA}", cookieB))
        {
            Assert.Equal(HttpStatusCode.NotFound, getB.StatusCode);
        }

        using (var putB = await TestSupport.SendAsync(client, HttpMethod.Put, $"/api/events/{idA}", cookieB, body))
        {
            Assert.Equal(HttpStatusCode.NotFound, putB.StatusCode);
        }

        using (var delB = await TestSupport.SendAsync(client, HttpMethod.Delete, $"/api/events/{idA}", cookieB))
        {
            Assert.Equal(HttpStatusCode.NotFound, delB.StatusCode);
        }

        using (var todayB = await TestSupport.SendAsync(client, HttpMethod.Get, "/", cookieB))
        {
            var htmlB = await todayB.Content.ReadAsStringAsync();
            Assert.DoesNotContain("Lịch lặp của A", htmlB, StringComparison.Ordinal);
        }
    }

    private sealed record FixedClock(DateTime UtcNow) : IClock;
}

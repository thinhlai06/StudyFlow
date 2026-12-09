using System.Net;
using StudyFlow.Domain.Modules.Calendar;
using StudyFlow.Domain.Modules.Subjects;

namespace StudyFlow.Integration.Tests.Calendar;

/// <summary>US-11 AC 9 (R1): hai khong gian an danh tach biet hoan toan tren API lich.</summary>
public sealed class CalendarIsolationTests(PostgresDatabaseFixture db) : IClassFixture<PostgresDatabaseFixture>
{
    private static readonly DateTime Now = new(2026, 12, 7, 8, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task SpaceB_CannotSeeSpaceAsCalendarEvents()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);
        var cookieA = await TestSupport.OpenNewSpaceAsync(client);
        var cookieB = await TestSupport.OpenNewSpaceAsync(client);
        var ownerA = Guid.ParseExact(cookieA, "N");

        await using (var asA = db.CreateContext(ownerA, Now))
        {
            var subject = new Subject("Toán", "#2563EB");
            asA.Set<Subject>().Add(subject);
            await asA.SaveChangesAsync();

            asA.Set<CalendarEvent>().Add(new CalendarEvent(
                "Ôn giữa kỳ Toán",
                new DateTime(2026, 12, 7, 1, 0, 0, DateTimeKind.Utc),
                new DateTime(2026, 12, 7, 2, 30, 0, DateTimeKind.Utc),
                allDay: false,
                subjectId: subject.Id,
                note: "Chương 3"));
            await asA.SaveChangesAsync();
        }

        const string url = "/api/calendar/events?start=2026-12-01T00:00:00Z&end=2027-01-01T00:00:00Z";

        using var responseB = await TestSupport.SendAsync(client, HttpMethod.Get, url, cookieB);
        Assert.Equal(HttpStatusCode.OK, responseB.StatusCode);
        var listB = await TestSupport.ReadJsonAsync(responseB);
        Assert.Equal(0, listB.GetArrayLength());

        using var responseA = await TestSupport.SendAsync(client, HttpMethod.Get, url, cookieA);
        Assert.Equal(HttpStatusCode.OK, responseA.StatusCode);
        var listA = await TestSupport.ReadJsonAsync(responseA);
        var item = Assert.Single(listA.EnumerateArray());
        Assert.Equal("Ôn giữa kỳ Toán", item.GetProperty("title").GetString());
        Assert.Equal("Toán", item.GetProperty("subjectName").GetString());
        Assert.Equal("#2563EB", item.GetProperty("colorHex").GetString());
        Assert.Equal("Chương 3", item.GetProperty("note").GetString());
    }
}

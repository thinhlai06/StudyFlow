using System.Net;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Domain.Modules.Cards;

namespace StudyFlow.Integration.Tests.Cards;

/// <summary>
/// US-41 AC 3, 4, 5, 6 (R1, R2, R3): API GET /api/review/heatmap gom nhom theo mui gio chu so huu,
/// tinh chuoi hien tai/dai nhat, nam nhuan, validate year va co lap tuyet doi hai khong gian an danh.
/// </summary>
public sealed class ReviewHeatmapTests(PostgresDatabaseFixture db) : IClassFixture<PostgresDatabaseFixture>
{
    [Fact]
    public async Task GetHeatmap_AggregatesByOwnerTimeZone_ComputesStreaks_AndValidatesYear()
    {
        // 2026-12-21T03:00:00Z = 2026-12-21 10:00 gio VN.
        var fixedNowUtc = new DateTime(2026, 12, 21, 3, 0, 0, DateTimeKind.Utc);
        using var factory = new StudyFlowWebFactory(db.ConnectionString)
            .WithWebHostBuilder(b => b.ConfigureServices(s =>
            {
                s.RemoveAll<IClock>();
                s.AddSingleton<IClock>(new FixedClock(fixedNowUtc));
            }));
        using var client = TestSupport.NewClient(factory);
        var cookie = await TestSupport.OpenNewSpaceAsync(client);
        var owner = CardsTestSupport.OwnerIdOf(cookie);

        var deckId = (await CardsTestSupport.CreateDeckAsync(client, cookie, "IELTS Heatmap")).GetProperty("id").GetGuid();
        var cardId = (await CardsTestSupport.CreateCardAsync(client, cookie, deckId, "Q", "A")).GetProperty("id").GetGuid();

        await using (var seed = db.CreateContext(owner, fixedNowUtc))
        {
            seed.Set<ReviewLog>().AddRange(
                // Nam nhuan 2024: 1 ngay -> 1/366 = 0% (rounded 0), avg = 3
                new ReviewLog(cardId, ReviewGrade.Good, new DateTime(2024, 2, 29, 5, 0, 0, DateTimeKind.Utc), 0, 1),
                new ReviewLog(cardId, ReviewGrade.Good, new DateTime(2024, 2, 29, 6, 0, 0, DateTimeKind.Utc), 1, 6),
                new ReviewLog(cardId, ReviewGrade.Easy, new DateTime(2024, 2, 29, 7, 0, 0, DateTimeKind.Utc), 6, 20),
                // Bien nua dem 2026-12-19 / 2026-12-20 / 2026-12-21 (chuoi 3 ngay)
                new ReviewLog(cardId, ReviewGrade.Good, new DateTime(2026, 12, 19, 10, 0, 0, DateTimeKind.Utc), 0, 1),
                new ReviewLog(cardId, ReviewGrade.Good, new DateTime(2026, 12, 20, 16, 59, 59, DateTimeKind.Utc), 1, 6), // 23:59:59 VN 20/12
                new ReviewLog(cardId, ReviewGrade.Good, new DateTime(2026, 12, 20, 17, 0, 0, DateTimeKind.Utc), 6, 15), // 00:00:00 VN 21/12
                new ReviewLog(cardId, ReviewGrade.Easy, new DateTime(2026, 12, 21, 1, 0, 0, DateTimeKind.Utc), 15, 40)); // 08:00:00 VN 21/12
            await seed.SaveChangesAsync();
        }

        // Mac dinh: nam hien tai 2026
        using var res2026 = await TestSupport.SendAsync(client, HttpMethod.Get, "/api/review/heatmap", cookie);
        Assert.Equal(HttpStatusCode.OK, res2026.StatusCode);
        var json2026 = await TestSupport.ReadJsonAsync(res2026);
        Assert.Equal(2026, json2026.GetProperty("year").GetInt32());
        Assert.Equal(2024, json2026.GetProperty("minYear").GetInt32());
        Assert.Equal(2026, json2026.GetProperty("maxYear").GetInt32());
        Assert.Equal("2026-12-21", json2026.GetProperty("today").GetString());
        Assert.Equal(2, json2026.GetProperty("todayReviewed").GetInt32());
        Assert.Equal(3, json2026.GetProperty("currentStreak").GetInt32());
        Assert.Equal(3, json2026.GetProperty("longestStreak").GetInt32());
        Assert.Equal(3, json2026.GetProperty("days").GetArrayLength());

        // Nam 2024: giu nguyen streak toan lich su, chi tra ngay trong 2024
        using var res2024 = await TestSupport.SendAsync(client, HttpMethod.Get, "/api/review/heatmap?year=2024", cookie);
        Assert.Equal(HttpStatusCode.OK, res2024.StatusCode);
        var json2024 = await TestSupport.ReadJsonAsync(res2024);
        Assert.Equal(2024, json2024.GetProperty("year").GetInt32());
        Assert.Equal(3, json2024.GetProperty("dailyAverage").GetInt32());
        Assert.Equal(3, json2024.GetProperty("longestStreak").GetInt32());
        var onlyDay = Assert.Single(json2024.GetProperty("days").EnumerateArray());
        Assert.Equal("2024-02-29", onlyDay.GetProperty("date").GetString());
        Assert.Equal(3, onlyDay.GetProperty("count").GetInt32());

        // Nam ngoai khoang -> 400 ProblemDetails co errors.year
        using var badFuture = await TestSupport.SendAsync(client, HttpMethod.Get, "/api/review/heatmap?year=2027", cookie);
        Assert.Equal(HttpStatusCode.BadRequest, badFuture.StatusCode);
        var problem = await TestSupport.ReadJsonAsync(badFuture);
        Assert.True(problem.GetProperty("errors").TryGetProperty("year", out _));

        using var badPast = await TestSupport.SendAsync(client, HttpMethod.Get, "/api/review/heatmap?year=1999", cookie);
        Assert.Equal(HttpStatusCode.BadRequest, badPast.StatusCode);
    }

    [Fact]
    public async Task TwoAnonymousSpaces_HeatmapIsStrictlyIsolated()
    {
        var fixedNowUtc = new DateTime(2026, 12, 21, 3, 0, 0, DateTimeKind.Utc);
        using var factory = new StudyFlowWebFactory(db.ConnectionString)
            .WithWebHostBuilder(b => b.ConfigureServices(s =>
            {
                s.RemoveAll<IClock>();
                s.AddSingleton<IClock>(new FixedClock(fixedNowUtc));
            }));
        using var client = TestSupport.NewClient(factory);

        var cookieA = await TestSupport.OpenNewSpaceAsync(client);
        var cookieB = await TestSupport.OpenNewSpaceAsync(client);
        var ownerA = CardsTestSupport.OwnerIdOf(cookieA);

        var deckA = (await CardsTestSupport.CreateDeckAsync(client, cookieA, "Deck A")).GetProperty("id").GetGuid();
        var cardA = (await CardsTestSupport.CreateCardAsync(client, cookieA, deckA, "Front", "Back")).GetProperty("id").GetGuid();

        await using (var seed = db.CreateContext(ownerA, fixedNowUtc))
        {
            seed.Set<ReviewLog>().AddRange(
                new ReviewLog(cardA, ReviewGrade.Good, fixedNowUtc.AddDays(-1), 0, 1),
                new ReviewLog(cardA, ReviewGrade.Good, fixedNowUtc.AddMinutes(-5), 1, 6));
            await seed.SaveChangesAsync();
        }

        using var resA = await TestSupport.SendAsync(client, HttpMethod.Get, "/api/review/heatmap", cookieA);
        Assert.Equal(HttpStatusCode.OK, resA.StatusCode);
        var jsonA = await TestSupport.ReadJsonAsync(resA);
        Assert.Equal(1, jsonA.GetProperty("todayReviewed").GetInt32());
        Assert.Equal(2, jsonA.GetProperty("currentStreak").GetInt32());

        using var resB = await TestSupport.SendAsync(client, HttpMethod.Get, "/api/review/heatmap", cookieB);
        Assert.Equal(HttpStatusCode.OK, resB.StatusCode);
        var jsonB = await TestSupport.ReadJsonAsync(resB);
        Assert.Equal(0, jsonB.GetProperty("todayReviewed").GetInt32());
        Assert.Equal(0, jsonB.GetProperty("currentStreak").GetInt32());
        Assert.Equal(0, jsonB.GetProperty("longestStreak").GetInt32());
        Assert.Equal(0, jsonB.GetProperty("days").GetArrayLength());
    }

    private sealed class FixedClock(DateTime utcNow) : IClock
    {
        public DateTime UtcNow => utcNow;
    }
}

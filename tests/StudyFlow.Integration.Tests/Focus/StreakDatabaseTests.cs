using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using StudyFlow.Application.Modules.Platform.Ports;

namespace StudyFlow.Integration.Tests.Focus;

public sealed class StreakDatabaseTests(PostgresDatabaseFixture db) : IClassFixture<PostgresDatabaseFixture>
{
    private static readonly DateTime Now = new(2026, 4, 15, 18, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Api_Unauthenticated_Returns401()
    {
        using var factory = CreateFactory();
        using var client = TestSupport.NewClient(factory);

        using var response = await client.GetAsync("/api/streak");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Api_ComputesStreakFromFocusAndReviewLogs_AndUpdatesOnThresholdOrTimezoneChange()
    {
        using var factory = CreateFactory();
        using var client = TestSupport.NewClient(factory);
        var space = await TestSupport.OpenNewSpaceAsync(client);

        // 2026-04-14 18:00 UTC = 2026-04-15 01:00 +07:00 = 2026-04-14 14:00 EDT.
        await RecordAsync(client, space, "Focus", 10, new DateTime(2026, 4, 14, 18, 0, 0, DateTimeKind.Utc), "streak-day-minus-1");
        // 2026-04-15 16:59 UTC = 2026-04-15 23:59 +07:00 = 2026-04-15 12:59 EDT.
        await RecordAsync(client, space, "Focus", 5, new DateTime(2026, 4, 15, 16, 59, 0, DateTimeKind.Utc), "streak-before-midnight");
        // 2026-04-15 17:00 UTC = 2026-04-16 00:00 +07:00 = 2026-04-15 13:00 EDT.
        await RecordAsync(client, space, "Review", 5, new DateTime(2026, 4, 15, 17, 0, 0, DateTimeKind.Utc), "streak-at-midnight");

        var beforeTodayReached = await GetStreakAsync(client, space);
        AssertStreak(beforeTodayReached, current: 1, longest: 1, minutesToday: 5, thresholdMin: 10, minutesLeft: 5, todayReached: false);

        // Second Review session today (+5 min => 10 min total on 2026-04-16 +07:00).
        await RecordAsync(client, space, "Review", 5, new DateTime(2026, 4, 15, 17, 30, 0, DateTimeKind.Utc), "streak-today-second");
        var afterTodayReached = await GetStreakAsync(client, space);
        AssertStreak(afterTodayReached, current: 2, longest: 2, minutesToday: 10, thresholdMin: 10, minutesLeft: 0, todayReached: true);

        // Raising threshold to 15 drops 2026-04-16 (10 min) below threshold while keeping 2026-04-15 (15 min).
        await PatchSettingsAsync(client, space, """{"streakThresholdMin":15}""");
        var higherThreshold = await GetStreakAsync(client, space);
        AssertStreak(higherThreshold, current: 1, longest: 1, minutesToday: 10, thresholdMin: 15, minutesLeft: 5, todayReached: false);

        // Switching to America/New_York makes Now = 2026-04-15 (14:00 EDT), with 10 min on 2026-04-14 and 15 min on 2026-04-15.
        await PatchSettingsAsync(client, space, """{"timeZone":"America/New_York","streakThresholdMin":10}""");
        var newYorkStreak = await GetStreakAsync(client, space);
        AssertStreak(newYorkStreak, current: 2, longest: 2, minutesToday: 15, thresholdMin: 10, minutesLeft: 0, todayReached: true);
    }

    [Fact]
    public async Task ApiAndWidgets_IsolateTwoAnonymousSpaces()
    {
        using var factory = CreateFactory();
        using var client = TestSupport.NewClient(factory);
        var ownerA = await TestSupport.OpenNewSpaceAsync(client);
        var ownerB = await TestSupport.OpenNewSpaceAsync(client);

        await RecordAsync(client, ownerA, "Focus", 25, Now.AddMinutes(-30), "owner-a-focus-session");
        await RecordAsync(client, ownerA, "Review", 15, Now.AddMinutes(-10), "owner-a-review-session");

        var streakA = await GetStreakAsync(client, ownerA);
        var streakB = await GetStreakAsync(client, ownerB);

        AssertStreak(streakA, current: 1, longest: 1, minutesToday: 40, thresholdMin: 10, minutesLeft: 0, todayReached: true);
        AssertStreak(streakB, current: 0, longest: 0, minutesToday: 0, thresholdMin: 10, minutesLeft: 10, todayReached: false);

        using var widgetA = await TestSupport.SendAsync(client, HttpMethod.Get, "/test-streak-widgets/goal-ring", ownerA);
        using var widgetB = await TestSupport.SendAsync(client, HttpMethod.Get, "/test-streak-widgets/goal-ring", ownerB);
        var htmlA = await widgetA.Content.ReadAsStringAsync();
        var htmlB = await widgetB.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, widgetA.StatusCode);
        Assert.Equal(HttpStatusCode.OK, widgetB.StatusCode);
        Assert.Contains("aria-valuenow=\"40\"", htmlA, StringComparison.Ordinal);
        Assert.Contains("aria-valuenow=\"0\"", htmlB, StringComparison.Ordinal);

        using var badgeA = await TestSupport.SendAsync(client, HttpMethod.Get, "/test-streak-widgets/streak-badge", ownerA);
        using var badgeB = await TestSupport.SendAsync(client, HttpMethod.Get, "/test-streak-widgets/streak-badge", ownerB);
        var badgeTextA = NormalizeText(await badgeA.Content.ReadAsStringAsync());
        var badgeTextB = NormalizeText(await badgeB.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.OK, badgeA.StatusCode);
        Assert.Equal(HttpStatusCode.OK, badgeB.StatusCode);
        Assert.Contains("1 ngày", badgeTextA, StringComparison.Ordinal);
        Assert.Contains("Đã đủ ngưỡng 10 phút hôm nay", badgeTextA, StringComparison.Ordinal);
        Assert.Contains("0 ngày", badgeTextB, StringComparison.Ordinal);
        Assert.Contains("Bắt đầu chuỗi mới hôm nay", badgeTextB, StringComparison.Ordinal);
    }

    private static string NormalizeText(string html) =>
        System.Text.RegularExpressions.Regex.Replace(
            System.Text.RegularExpressions.Regex.Replace(html, "<[^>]+>", " "),
            @"\s+",
            " ").Trim();

    private WebApplicationFactory<Program> CreateFactory() =>
        new StudyFlowWebFactory(db.ConnectionString).WithWebHostBuilder(builder => builder.ConfigureServices(services =>
        {
            services.AddControllersWithViews().AddApplicationPart(typeof(StreakWidgetHostController).Assembly);
            services.RemoveAll<IClock>();
            services.AddSingleton<IClock, FixedClock>();
        }));

    private static async Task RecordAsync(
        HttpClient client, string space, string type, int minutes, DateTime endedAtUtc, string sessionKey)
    {
        var payload = new JsonObject
        {
            ["type"] = type,
            ["minutes"] = minutes,
            ["endedAtUtc"] = endedAtUtc,
            ["sessionKey"] = sessionKey,
        };
        using var response = await TestSupport.SendAsync(client, HttpMethod.Post, "/api/studylogs", space, payload.ToJsonString());
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    private static async Task PatchSettingsAsync(HttpClient client, string space, string json)
    {
        using var response = await TestSupport.SendAsync(client, HttpMethod.Patch, "/api/settings", space, json);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private static async Task<JsonElement> GetStreakAsync(HttpClient client, string space)
    {
        using var response = await TestSupport.SendAsync(client, HttpMethod.Get, "/api/streak", space);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await TestSupport.ReadJsonAsync(response);
    }

    private static void AssertStreak(
        JsonElement body, int current, int longest, int minutesToday, int thresholdMin, int minutesLeft, bool todayReached)
    {
        Assert.Equal(current, body.GetProperty("current").GetInt32());
        Assert.Equal(longest, body.GetProperty("longest").GetInt32());
        Assert.Equal(minutesToday, body.GetProperty("minutesToday").GetInt32());
        Assert.Equal(thresholdMin, body.GetProperty("thresholdMin").GetInt32());
        Assert.Equal(minutesLeft, body.GetProperty("minutesLeft").GetInt32());
        Assert.Equal(todayReached, body.GetProperty("todayReached").GetBoolean());
    }

    private sealed class FixedClock : IClock
    {
        public DateTime UtcNow => Now;
    }
}

using System.Net;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using StudyFlow.Application.Modules.Platform.Ports;

namespace StudyFlow.Integration.Tests.Platform;

/// <summary>
/// US-05 AC 2, 3, 4, 6, 8: PATCH /api/settings cap nhat ngay trang Hom nay (/), GoalRing, /api/streak,
/// kiem tra bien ProblemDetails 400 va co lap hai khong gian an danh (R1).
/// </summary>
public sealed class PersonalSettingsIntegrationTests(PostgresDatabaseFixture db) : IClassFixture<PostgresDatabaseFixture>
{
    [Fact]
    public async Task PatchSettings_UpdatesTodayGreetingGoalRingAndStreak_AndBlankNameClearsIt()
    {
        var fixedNowUtc = new DateTime(2026, 12, 15, 15, 30, 0, DateTimeKind.Utc);
        using var factory = new StudyFlowWebFactory(db.ConnectionString)
            .WithWebHostBuilder(b => b.ConfigureServices(s =>
            {
                s.RemoveAll<IClock>();
                s.AddSingleton<IClock>(new FixedClock(fixedNowUtc));
            }));
        using var client = TestSupport.NewClient(factory);
        var cookie = await TestSupport.OpenNewSpaceAsync(client);

        using var logRes = await TestSupport.SendAsync(
            client,
            HttpMethod.Post,
            "/api/studylogs",
            cookie,
            JsonSerializer.Serialize(new
            {
                type = "Focus",
                minutes = 12,
                endedAtUtc = fixedNowUtc.ToString("O"),
                sessionKey = $"pomo-{Guid.NewGuid():N}",
            }));
        Assert.True(logRes.StatusCode is HttpStatusCode.Created or HttpStatusCode.OK);

        using var patchRes = await TestSupport.SendAsync(
            client,
            HttpMethod.Patch,
            "/api/settings",
            cookie,
            JsonSerializer.Serialize(new
            {
                displayName = "Minh",
                dailyGoalMin = 90,
                streakThresholdMin = 15,
                timeZone = "Asia/Tokyo",
            }));
        Assert.Equal(HttpStatusCode.OK, patchRes.StatusCode);

        var saved = await TestSupport.ReadJsonAsync(patchRes);
        Assert.Equal("Minh", saved.GetProperty("displayName").GetString());
        Assert.Equal(90, saved.GetProperty("dailyGoalMin").GetInt32());
        Assert.Equal(15, saved.GetProperty("streakThresholdMin").GetInt32());
        Assert.Equal("Asia/Tokyo", saved.GetProperty("timeZone").GetString());

        using var todayRes = await TestSupport.SendAsync(client, HttpMethod.Get, "/", cookie);
        Assert.Equal(HttpStatusCode.OK, todayRes.StatusCode);
        var todayHtml = await todayRes.Content.ReadAsStringAsync();
        Assert.Contains("Minh", todayHtml, StringComparison.Ordinal);
        Assert.Contains("/ 90 phút", todayHtml, StringComparison.Ordinal);

        using var streakRes = await TestSupport.SendAsync(client, HttpMethod.Get, "/api/streak", cookie);
        Assert.Equal(HttpStatusCode.OK, streakRes.StatusCode);
        var streak = await TestSupport.ReadJsonAsync(streakRes);
        Assert.Equal(15, streak.GetProperty("thresholdMin").GetInt32());
        Assert.Equal(12, streak.GetProperty("minutesToday").GetInt32());
        Assert.False(streak.GetProperty("todayReached").GetBoolean());

        using var clearRes = await TestSupport.SendAsync(
            client,
            HttpMethod.Patch,
            "/api/settings",
            cookie,
            JsonSerializer.Serialize(new { displayName = (string?)null }));
        Assert.Equal(HttpStatusCode.OK, clearRes.StatusCode);

        using var todayClearedRes = await TestSupport.SendAsync(client, HttpMethod.Get, "/", cookie);
        var todayClearedHtml = await todayClearedRes.Content.ReadAsStringAsync();
        Assert.DoesNotContain("Minh", todayClearedHtml, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(9, 10, "Asia/Ho_Chi_Minh", "dailyGoalMin")]
    [InlineData(721, 10, "Asia/Ho_Chi_Minh", "dailyGoalMin")]
    [InlineData(60, 0, "Asia/Ho_Chi_Minh", "streakThresholdMin")]
    [InlineData(60, 121, "Asia/Ho_Chi_Minh", "streakThresholdMin")]
    [InlineData(60, 10, "Mars/Olympus", "timeZone")]
    public async Task InvalidSettings_Returns400ProblemDetailsOnExactField_AndKeepsPreviousValues(
        int dailyGoalMin,
        int streakThresholdMin,
        string timeZone,
        string expectedField)
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);
        var cookie = await TestSupport.OpenNewSpaceAsync(client);

        using var badRes = await TestSupport.SendAsync(
            client,
            HttpMethod.Patch,
            "/api/settings",
            cookie,
            JsonSerializer.Serialize(new
            {
                displayName = "An",
                dailyGoalMin,
                streakThresholdMin,
                timeZone,
            }));

        Assert.Equal(HttpStatusCode.BadRequest, badRes.StatusCode);
        var problem = await TestSupport.ReadJsonAsync(badRes);
        Assert.True(problem.GetProperty("errors").TryGetProperty(expectedField, out _));

        using var getRes = await TestSupport.SendAsync(client, HttpMethod.Get, "/api/settings", cookie);
        var current = await TestSupport.ReadJsonAsync(getRes);
        Assert.Equal(60, current.GetProperty("dailyGoalMin").GetInt32());
        Assert.Equal(10, current.GetProperty("streakThresholdMin").GetInt32());
        Assert.True(current.GetProperty("displayName").ValueKind == JsonValueKind.Null);
    }

    [Fact]
    public async Task TooLongDisplayName_Returns400OnDisplayName()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);
        var cookie = await TestSupport.OpenNewSpaceAsync(client);

        using var badRes = await TestSupport.SendAsync(
            client,
            HttpMethod.Patch,
            "/api/settings",
            cookie,
            JsonSerializer.Serialize(new { displayName = new string('A', 51) }));

        Assert.Equal(HttpStatusCode.BadRequest, badRes.StatusCode);
        var problem = await TestSupport.ReadJsonAsync(badRes);
        Assert.True(problem.GetProperty("errors").TryGetProperty("displayName", out _));
    }

    [Fact]
    public async Task TwoAnonymousSpaces_SettingsAreIsolated()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);
        var cookieA = await TestSupport.OpenNewSpaceAsync(client);
        var cookieB = await TestSupport.OpenNewSpaceAsync(client);

        using var patchA = await TestSupport.SendAsync(
            client,
            HttpMethod.Patch,
            "/api/settings",
            cookieA,
            JsonSerializer.Serialize(new
            {
                displayName = "Space A",
                dailyGoalMin = 120,
                streakThresholdMin = 25,
                timeZone = "Asia/Tokyo",
            }));
        Assert.Equal(HttpStatusCode.OK, patchA.StatusCode);

        using var getB = await TestSupport.SendAsync(client, HttpMethod.Get, "/api/settings", cookieB);
        var b = await TestSupport.ReadJsonAsync(getB);
        Assert.True(b.GetProperty("displayName").ValueKind == JsonValueKind.Null);
        Assert.Equal(60, b.GetProperty("dailyGoalMin").GetInt32());
        Assert.Equal(10, b.GetProperty("streakThresholdMin").GetInt32());
        Assert.NotEqual("Asia/Tokyo", b.GetProperty("timeZone").GetString());
    }

    private sealed record FixedClock(DateTime UtcNow) : IClock;
}

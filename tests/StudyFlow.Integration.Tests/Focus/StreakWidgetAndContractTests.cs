using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using StudyFlow.Application.Modules.Calendar.Ports;
using StudyFlow.Application.Modules.Focus.Ports;
using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Application.Modules.Subjects.Ports;
using StudyFlow.Domain.Modules.Calendar;
using StudyFlow.Domain.SharedKernel;

namespace StudyFlow.Integration.Tests.Focus;

[Route("test-streak-widgets")]
public sealed class StreakWidgetHostController : Controller
{
    [HttpGet("goal-ring")]
    public IActionResult GoalRing() => ViewComponent("GoalRing");

    [HttpGet("streak-badge")]
    public IActionResult StreakBadge() => ViewComponent("StreakBadge");
}

public sealed partial class StreakWidgetAndContractTests
{
    private static readonly DateTime NowUtc = new(2026, 4, 15, 10, 0, 0, DateTimeKind.Utc);
    private static readonly DateOnly Today = LearningDay.From(NowUtc, "Asia/Ho_Chi_Minh").Date;

    [GeneratedRegex("<[^>]+>")]
    private static partial Regex HtmlTags();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();

    [GeneratedRegex("class=\"sf-streak-day")]
    private static partial Regex StreakDaySegment();

    [GeneratedRegex("sf-streak-day is-reached")]
    private static partial Regex ReachedStreakDaySegment();

    [Fact]
    public async Task Ac10_GoalRing_UnderGoal_ShowsProgressAndRemainingMinutes()
    {
        var logs = new FakeStudyLogService(new Dictionary<DateOnly, int> { [Today] = 42 });
        var settings = new FakeOwnerSettings("Asia/Ho_Chi_Minh", dailyGoalMin: 60, streakThresholdMin: 10);
        using var factory = CreateFactory(logs, settings);
        using var client = factory.CreateClient();

        var html = await client.GetStringAsync("/test-streak-widgets/goal-ring");
        var text = NormalizeText(html);

        Assert.Contains("<section class=\"sf-card card h-100 sf-stat-card sf-stat-goal\"", html, StringComparison.Ordinal);
        Assert.Contains("bi-stopwatch", html, StringComparison.Ordinal);
        Assert.Contains("42 / 60 phút", text, StringComparison.Ordinal);
        Assert.Contains("Còn 18 phút nữa là đạt mục tiêu", text, StringComparison.Ordinal);
        Assert.Contains("role=\"progressbar\"", html, StringComparison.Ordinal);
        Assert.Contains("aria-valuenow=\"42\"", html, StringComparison.Ordinal);
        Assert.Contains("aria-valuemin=\"0\"", html, StringComparison.Ordinal);
        Assert.Contains("aria-valuemax=\"60\"", html, StringComparison.Ordinal);
        Assert.Contains("sf-stat-bar-primary", html, StringComparison.Ordinal);
        Assert.DoesNotContain("sf-stat-goal-reached", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Ac10_GoalRing_AtOrAboveGoal_ShowsSuccessState()
    {
        var logs = new FakeStudyLogService(new Dictionary<DateOnly, int> { [Today] = 75 });
        var settings = new FakeOwnerSettings("Asia/Ho_Chi_Minh", dailyGoalMin: 60, streakThresholdMin: 10);
        using var factory = CreateFactory(logs, settings);
        using var client = factory.CreateClient();

        var html = await client.GetStringAsync("/test-streak-widgets/goal-ring");
        var text = NormalizeText(html);

        Assert.Contains("sf-stat-goal-reached", html, StringComparison.Ordinal);
        Assert.Contains("sf-stat-bar-success", html, StringComparison.Ordinal);
        Assert.Contains("75 / 60 phút", text, StringComparison.Ordinal);
        Assert.Contains("Đạt mục tiêu", text, StringComparison.Ordinal);
        Assert.Contains("aria-label=\"75 trên 60 phút\"", html, StringComparison.Ordinal);
        Assert.Contains("aria-valuenow=\"60\"", html, StringComparison.Ordinal);
        Assert.Contains("aria-valuemax=\"60\"", html, StringComparison.Ordinal);
        Assert.Contains("width: 100%", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Ac09_StreakBadge_ZeroStreak_ShowsStartPromptAnd7DayStrip()
    {
        var logs = new FakeStudyLogService();
        var settings = new FakeOwnerSettings("Asia/Ho_Chi_Minh", dailyGoalMin: 60, streakThresholdMin: 10);
        using var factory = CreateFactory(logs, settings);
        using var client = factory.CreateClient();

        var html = await client.GetStringAsync("/test-streak-widgets/streak-badge");
        var text = NormalizeText(html);

        Assert.Contains("<section class=\"sf-card card h-100 sf-stat-card sf-stat-streak\"", html, StringComparison.Ordinal);
        Assert.Contains("bi-fire", html, StringComparison.Ordinal);
        Assert.Contains("0 ngày", text, StringComparison.Ordinal);
        Assert.Contains("Dài nhất: 0 ngày", text, StringComparison.Ordinal);
        Assert.Contains("Bắt đầu chuỗi mới hôm nay", text, StringComparison.Ordinal);
        Assert.Contains("7 ngày gần nhất: đạt 0/7 ngày", text, StringComparison.Ordinal);
        Assert.Equal(7, StreakDaySegment().Count(html));
        Assert.DoesNotContain("is-reached", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Ac09_StreakBadge_ActiveStreakNotReachedToday_ShowsMinutesLeft()
    {
        var logs = new FakeStudyLogService(new Dictionary<DateOnly, int>
        {
            [Today.AddDays(-12)] = 15,
            [Today.AddDays(-11)] = 15,
            [Today.AddDays(-10)] = 15,
            [Today.AddDays(-9)] = 15,
            [Today.AddDays(-8)] = 15,
            [Today.AddDays(-3)] = 10,
            [Today.AddDays(-2)] = 12,
            [Today.AddDays(-1)] = 20,
            [Today] = 4,
        });
        var settings = new FakeOwnerSettings("Asia/Ho_Chi_Minh", dailyGoalMin: 60, streakThresholdMin: 10);
        using var factory = CreateFactory(logs, settings);
        using var client = factory.CreateClient();

        var html = await client.GetStringAsync("/test-streak-widgets/streak-badge");
        var text = NormalizeText(html);

        Assert.Contains("3 ngày", text, StringComparison.Ordinal);
        Assert.Contains("Dài nhất: 5 ngày", text, StringComparison.Ordinal);
        Assert.Contains("Còn 6 phút để giữ chuỗi", text, StringComparison.Ordinal);
        Assert.Contains("7 ngày gần nhất: đạt 3/7 ngày", text, StringComparison.Ordinal);
        Assert.Equal(7, StreakDaySegment().Count(html));
        Assert.Equal(3, ReachedStreakDaySegment().Count(html));
    }

    [Fact]
    public async Task Ac09_StreakBadge_TodayReached_ShowsThresholdReached()
    {
        var logs = new FakeStudyLogService(new Dictionary<DateOnly, int>
        {
            [Today.AddDays(-1)] = 15,
            [Today] = 12,
        });
        var settings = new FakeOwnerSettings("Asia/Ho_Chi_Minh", dailyGoalMin: 60, streakThresholdMin: 10);
        using var factory = CreateFactory(logs, settings);
        using var client = factory.CreateClient();

        var html = await client.GetStringAsync("/test-streak-widgets/streak-badge");
        var text = NormalizeText(html);

        Assert.Contains("sf-stat-streak-reached", html, StringComparison.Ordinal);
        Assert.Contains("2 ngày", text, StringComparison.Ordinal);
        Assert.Contains("Dài nhất: 2 ngày", text, StringComparison.Ordinal);
        Assert.Contains("Đã đủ ngưỡng 10 phút hôm nay", text, StringComparison.Ordinal);
        Assert.Contains("7 ngày gần nhất: đạt 2/7 ngày", text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Ac09_Ac10_TodayPage_RendersGoalRingAndStreakBadgeInMetricsRow()
    {
        var logs = new FakeStudyLogService(new Dictionary<DateOnly, int>
        {
            [Today.AddDays(-2)] = 15,
            [Today.AddDays(-1)] = 20,
            [Today] = 42,
        });
        var settings = new FakeOwnerSettings("Asia/Ho_Chi_Minh", dailyGoalMin: 60, streakThresholdMin: 10);
        using var factory = CreateFactory(logs, settings).WithWebHostBuilder(builder =>
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<ICalendarEventRepository>();
                services.RemoveAll<ISubjectLookup>();
                services.AddScoped<ICalendarEventRepository, EmptyCalendarRepo>();
                services.AddScoped<ISubjectLookup, EmptySubjectLookup>();
            }));
        using var client = factory.CreateClient();

        var html = await client.GetStringAsync("/");
        var text = NormalizeText(html);

        Assert.Contains("data-sf-today-row=\"metrics\"", html, StringComparison.Ordinal);
        Assert.Contains("42 / 60 phút", text, StringComparison.Ordinal);
        Assert.Contains("Còn 18 phút nữa là đạt mục tiêu", text, StringComparison.Ordinal);
        Assert.Contains("3 ngày", text, StringComparison.Ordinal);
        Assert.Contains("Dài nhất: 3 ngày", text, StringComparison.Ordinal);
        Assert.Contains("Đã đủ ngưỡng 10 phút hôm nay", text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Ac08_StreakApi_ReturnsExactContractFields()
    {
        var logs = new FakeStudyLogService(new Dictionary<DateOnly, int>
        {
            [Today.AddDays(-1)] = 15,
            [Today] = 25,
        });
        var settings = new FakeOwnerSettings("Asia/Ho_Chi_Minh", dailyGoalMin: 60, streakThresholdMin: 10);
        using var factory = CreateFactory(logs, settings);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/api/streak");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await TestSupport.ReadJsonAsync(response);
        var properties = body.EnumerateObject().Select(p => p.Name).OrderBy(name => name, StringComparer.Ordinal).ToArray();
        Assert.Equal(
            ["current", "longest", "minutesLeft", "minutesToday", "thresholdMin", "todayReached"],
            properties);
        Assert.Equal(2, body.GetProperty("current").GetInt32());
        Assert.Equal(2, body.GetProperty("longest").GetInt32());
        Assert.Equal(25, body.GetProperty("minutesToday").GetInt32());
        Assert.Equal(10, body.GetProperty("thresholdMin").GetInt32());
        Assert.Equal(0, body.GetProperty("minutesLeft").GetInt32());
        Assert.True(body.GetProperty("todayReached").GetBoolean());
    }

    [Fact]
    public async Task SiteCss_DefinesStatCardStylesWithDesignTokens()
    {
        using var factory = new StudyFlowWebFactory();
        using var client = factory.CreateClient();

        var css = await client.GetStringAsync("/css/site.css");
        var marker = "/* ---------- Thẻ chỉ số (StatCard) ---------- */";
        var index = css.IndexOf(marker, StringComparison.Ordinal);

        Assert.True(index >= 0, "Thieu muc StatCard o cuoi site.css.");
        var statSection = css[index..];
        Assert.Contains(".sf-stat-card", statSection, StringComparison.Ordinal);
        Assert.Contains(".sf-streak-strip", statSection, StringComparison.Ordinal);
        Assert.Contains("var(--sf-", statSection, StringComparison.Ordinal);
        Assert.DoesNotMatch("#[0-9A-Fa-f]{3,8}", statSection);
    }

    private static string NormalizeText(string html) =>
        Whitespace().Replace(HtmlTags().Replace(html, " "), " ").Trim();

    private static Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory<Program> CreateFactory(
        FakeStudyLogService logs,
        FakeOwnerSettings settings) =>
        new StudyFlowWebFactory().WithWebHostBuilder(builder => builder.ConfigureServices(services =>
        {
            services.AddControllersWithViews().AddApplicationPart(typeof(StreakWidgetHostController).Assembly);
            services.RemoveAll<IStudyLogService>();
            services.RemoveAll<IOwnerSettings>();
            services.RemoveAll<IClock>();
            services.AddSingleton<IStudyLogService>(logs);
            services.AddSingleton<IOwnerSettings>(settings);
            services.AddSingleton<IClock>(new FakeClock(NowUtc));
        }));

    private sealed record FakeClock(DateTime UtcNow) : IClock;

    private sealed class FakeOwnerSettings(string timeZone, int dailyGoalMin, int streakThresholdMin) : IOwnerSettings
    {
        public Task<OwnerSettingsDto> GetAsync(CancellationToken cancellationToken) =>
            Task.FromResult(new OwnerSettingsDto(null, timeZone, dailyGoalMin, streakThresholdMin));

        public Task<OwnerSettingsDto> UpdateAsync(UpdateOwnerSettingsRequest request, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }

    private sealed class FakeStudyLogService(IReadOnlyDictionary<DateOnly, int>? minutesByDay = null) : IStudyLogService
    {
        private readonly IReadOnlyDictionary<DateOnly, int> data = minutesByDay ?? new Dictionary<DateOnly, int>();

        public Task<IReadOnlyDictionary<DateOnly, int>> GetMinutesByDayAsync(DateOnly from, DateOnly toDay, CancellationToken ct) =>
            Task.FromResult(data);

        public Task<RecordStudyLogResult> RecordAsync(RecordStudyLogRequest request, CancellationToken ct) =>
            throw new NotSupportedException();

        public Task<StudySummaryResult> GetSummaryAsync(DateOnly from, DateOnly toDay, StudyGroupBy groupBy, CancellationToken ct) =>
            throw new NotSupportedException();
    }

    private sealed class EmptyCalendarRepo : ICalendarEventRepository
    {
        public Task<IReadOnlyList<CalendarEvent>> ListInRangeAsync(DateTime rangeStartUtc, DateTime rangeEndUtc, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<CalendarEvent>>([]);

        public Task<CalendarEvent?> FindAsync(Guid id, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<int> CountAsync(CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task AddAsync(CalendarEvent calendarEvent, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task UpdateAsync(CalendarEvent calendarEvent, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task DeleteAsync(CalendarEvent calendarEvent, CancellationToken cancellationToken) => throw new NotSupportedException();
    }

    private sealed class EmptySubjectLookup : ISubjectLookup
    {
        public Task<bool> ExistsAsync(Guid subjectId, CancellationToken ct) => Task.FromResult(false);

        public Task<IReadOnlyDictionary<Guid, SubjectRef>> GetManyAsync(IEnumerable<Guid> ids, CancellationToken ct) =>
            Task.FromResult<IReadOnlyDictionary<Guid, SubjectRef>>(new Dictionary<Guid, SubjectRef>());
    }
}

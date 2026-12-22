using System.Collections.Concurrent;
using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using StudyFlow.Application.Modules.Calendar.Ports;
using StudyFlow.Application.Modules.Cards.Ports;
using StudyFlow.Application.Modules.Focus.Ports;
using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Application.Modules.Subjects.Ports;
using StudyFlow.Application.Modules.Tasks;
using StudyFlow.Domain.Modules.Calendar;
using StudyFlow.Domain.Modules.Cards;
using StudyFlow.Domain.Modules.Tasks;
using StudyFlow.Web.Modules.Today;

namespace StudyFlow.Integration.Tests.Today;

/// <summary>US-36 AC 1-8: khung trang Hom nay, co lap loi widget, TodayEvents va co lap hai khong gian.</summary>
public sealed partial class TodayPageIntegrationTests
{
    [GeneratedRegex(@"<h1[\s>]")]
    private static partial Regex H1Tag();

    private static DateTime Utc(int y, int m, int d, int h, int min) => new(y, m, d, h, min, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Ac01_Ac07_TodayPage_RendersGreetingDateAndActionButtonsInOwnerTimeZone()
    {
        // 2026-12-07 18:30 UTC -> 01:30 Tue 8 Dec in HCM; 13:30 Mon 7 Dec in New York.
        var nowUtc = Utc(2026, 12, 7, 18, 30);

        using var hcmFactory = CreateFactory(
            nowUtc,
            new OwnerSettingsDto("Minh", "Asia/Ho_Chi_Minh", 60, 10),
            []);
        using var hcmClient = hcmFactory.CreateClient();

        using var hcmResponse = await hcmClient.GetAsync("/");
        var hcmHtml = await hcmResponse.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, hcmResponse.StatusCode);
        Assert.Single(H1Tag().Matches(hcmHtml));
        Assert.Contains("Chào buổi sáng, Minh", hcmHtml, StringComparison.Ordinal);
        Assert.Contains("Thứ Ba, 8 tháng 12", hcmHtml, StringComparison.Ordinal);
        Assert.Contains("Bắt đầu Pomodoro", hcmHtml, StringComparison.Ordinal);
        Assert.Contains("href=\"/tap-trung\"", hcmHtml, StringComparison.Ordinal);
        Assert.Contains("Ôn thẻ đến hạn", hcmHtml, StringComparison.Ordinal);
        Assert.Contains("href=\"/the/on\"", hcmHtml, StringComparison.Ordinal);
        Assert.Matches(@"/today/today\.css\?v=[A-Za-z0-9_-]+", hcmHtml);

        using var nyFactory = CreateFactory(
            nowUtc,
            new OwnerSettingsDto(null, "America/New_York", 60, 10),
            []);
        using var nyClient = nyFactory.CreateClient();

        var nyHtml = await nyClient.GetStringAsync("/");
        Assert.Contains("Xin chào", nyHtml, StringComparison.Ordinal);
        Assert.Contains("Thứ Hai, 7 tháng 12", nyHtml, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Ac02_TodayPage_RendersAllFiveWidgetsInBentoRowsWhenRegistered()
    {
        using var factory = CreateFactory(
            Utc(2026, 12, 7, 2, 0),
            new OwnerSettingsDto("Minh", "Asia/Ho_Chi_Minh", 60, 10),
            []);
        using var client = factory.CreateClient();

        var html = await client.GetStringAsync("/");

        var iGoal = html.IndexOf("Học hôm nay", StringComparison.Ordinal);
        var iStreak = html.IndexOf("Chuỗi học", StringComparison.Ordinal);
        var iTasks = html.IndexOf("Việc hôm nay", StringComparison.Ordinal);
        var iEvents = html.IndexOf("Lịch hôm nay", StringComparison.Ordinal);
        var iCards = html.IndexOf("Thẻ cần ôn", StringComparison.Ordinal);

        Assert.True(iGoal > 0, "Thieu widget GoalRing");
        Assert.True(iStreak > iGoal, "StreakBadge phai dung sau GoalRing");
        Assert.True(iEvents > iStreak, "TodayEvents phai dung sau hang 1");
        Assert.True(iTasks > iEvents, "TodayTasks phai dung sau TodayEvents trong hang 2 3 cot");
        Assert.True(iCards > iTasks, "DueCards phai dung sau TodayTasks trong hang 2 3 cot");
        Assert.Contains("data-sf-today-row=\"metrics\"", html, StringComparison.Ordinal);
        Assert.Contains("data-sf-today-row=\"work\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("data-sf-today-row=\"review\"", html, StringComparison.Ordinal);
        Assert.Contains("col-xl-4", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Ac03_ThrowingWidget_IsHiddenAndLogged_WhilePageStillReturns200()
    {
        var logs = new InMemoryLoggerProvider();

        using var factory = new StudyFlowWebFactory().WithWebHostBuilder(builder =>
        {
            builder.ConfigureLogging(logging => logging.AddProvider(logs));
            builder.ConfigureServices(services =>
            {
                services.AddScoped<IStudyTaskRepository, EmptyStudyTaskRepository>();
                services.RemoveAll<IClock>();
                services.RemoveAll<IOwnerSettings>();
                services.RemoveAll<ICalendarEventRepository>();
                services.RemoveAll<IStudyLogService>();
                services.AddSingleton<IClock>(new FakeClock(Utc(2026, 12, 7, 2, 0)));
                services.AddSingleton<IOwnerSettings>(new FakeOwnerSettings(new OwnerSettingsDto("Minh", "Asia/Ho_Chi_Minh", 60, 10)));
                services.AddScoped<ICalendarEventRepository, ThrowingCalendarEventRepository>();
                services.AddSingleton<IStudyLogService>(new EmptyStudyLogService());
            });
        });

        using var client = factory.CreateClient();
        using var response = await client.GetAsync("/");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.DoesNotContain("secret-calendar-failure", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Lịch hôm nay", html, StringComparison.Ordinal);
        Assert.Contains("Việc hôm nay", html, StringComparison.Ordinal);
        Assert.Contains("Học hôm nay", html, StringComparison.Ordinal);
        Assert.Contains(logs.Entries, e => e.Level == LogLevel.Warning && e.Message.Contains("TodayEvents", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Ac03_SafeWidgetInvoker_DoesNotSwallowOperationCanceledException()
    {
        var logger = new InMemoryLoggerProvider().CreateLogger("test");
        var helper = new CancelingViewComponentHelper();

        await Assert.ThrowsAsync<OperationCanceledException>(
            () => SafeWidgetInvoker.TryInvokeAsync(helper, logger, "TodayEvents"));
    }

    [Fact]
    public async Task Ac04_Ac05_MissingWidgetsAreHidden_AndNewUserSeesEmptyStateGuidanceWithActionLink()
    {
        using var factory = CreateFactory(
            Utc(2026, 12, 7, 2, 0),
            new OwnerSettingsDto(null, "Asia/Ho_Chi_Minh", 60, 10),
            []);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Lịch hôm nay", html, StringComparison.Ordinal);
        Assert.Contains("Hôm nay chưa có lịch học", html, StringComparison.Ordinal);
        Assert.Contains("Thêm lịch", html, StringComparison.Ordinal);
        Assert.Contains("href=\"/lich?add=1\"", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Ac06_TodayEvents_RendersAllDayOvernightAndTodayTimed_ExcludesTomorrow_AndShowsMoreCount()
    {
        var mathId = Guid.NewGuid();
        var events = new List<CalendarEvent>
        {
            CalendarEvent.Create("Toán 08:00", Utc(2026, 12, 7, 1, 0), Utc(2026, 12, 7, 2, 30), false, mathId),
            CalendarEvent.Create("Vắt đêm 23:30", Utc(2026, 12, 6, 16, 30), Utc(2026, 12, 6, 17, 30)),
            CalendarEvent.Create("Ngày mai 00:00", Utc(2026, 12, 7, 17, 0), Utc(2026, 12, 7, 18, 0)),
            CalendarEvent.Create("Thi học kỳ cả ngày", Utc(2026, 12, 7, 0, 0), Utc(2026, 12, 8, 0, 0), true, mathId),
            CalendarEvent.Create("Sự kiện 4", Utc(2026, 12, 7, 3, 0), Utc(2026, 12, 7, 4, 0)),
            CalendarEvent.Create("Sự kiện 5", Utc(2026, 12, 7, 5, 0), Utc(2026, 12, 7, 6, 0)),
            CalendarEvent.Create("Sự kiện 6", Utc(2026, 12, 7, 7, 0), Utc(2026, 12, 7, 8, 0)),
            CalendarEvent.Create("Sự kiện 7 bị ẩn", Utc(2026, 12, 7, 9, 0), Utc(2026, 12, 7, 10, 0)),
        };

        using var factory = CreateFactory(
            Utc(2026, 12, 7, 2, 0),
            new OwnerSettingsDto("Minh", "Asia/Ho_Chi_Minh", 60, 10),
            events,
            new Dictionary<Guid, SubjectRef> { [mathId] = new(mathId, "Toán", "#2563EB") });
        using var client = factory.CreateClient();

        var html = await client.GetStringAsync("/");

        var iAllDay = html.IndexOf("Thi học kỳ cả ngày", StringComparison.Ordinal);
        var iOvernight = html.IndexOf("Vắt đêm 23:30", StringComparison.Ordinal);
        var iMorning = html.IndexOf("Toán 08:00", StringComparison.Ordinal);

        Assert.True(iAllDay > 0);
        Assert.True(iOvernight > iAllDay);
        Assert.True(iMorning > iOvernight);
        Assert.DoesNotContain("Ngày mai 00:00", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Sự kiện 7 bị ẩn", html, StringComparison.Ordinal);
        Assert.Contains("và 1 sự kiện khác", html, StringComparison.Ordinal);
        Assert.Contains("sf-timeline-row--highlight", html, StringComparison.Ordinal);
        Assert.Contains("Đang diễn ra", html, StringComparison.Ordinal);
        Assert.Contains("href=\"/lich?add=1\"", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Ui03_TodayStyles_AlignPageHeaderAndBentoGridAt1220px_AndKeep44pxAddDashedButton()
    {
        using var factory = new StudyFlowWebFactory();
        using var client = factory.CreateClient();

        using var cssResponse = await client.GetAsync("/today/today.css");
        var css = await cssResponse.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, cssResponse.StatusCode);
        Assert.Contains(".sf-page-header", css, StringComparison.Ordinal);
        Assert.Contains(".sf-today-grid", css, StringComparison.Ordinal);
        Assert.Contains("max-width: 1220px", css, StringComparison.Ordinal);
        Assert.Contains(".sf-today-add-dashed", css, StringComparison.Ordinal);
        Assert.Contains("min-height: 44px", css, StringComparison.Ordinal);
    }

    private static WebApplicationFactory<Program> CreateFactory(
        DateTime nowUtc,
        OwnerSettingsDto ownerSettings,
        IReadOnlyList<CalendarEvent> events,
        IReadOnlyDictionary<Guid, SubjectRef>? subjects = null,
        Action<IServiceCollection>? configureExtraServices = null) =>
        new StudyFlowWebFactory().WithWebHostBuilder(builder => builder.ConfigureServices(services =>
        {
            services.RemoveAll<IClock>();
            services.RemoveAll<IOwnerSettings>();
            services.RemoveAll<ICalendarEventRepository>();
            services.RemoveAll<ISubjectLookup>();
            services.RemoveAll<IStudyLogService>();
            services.RemoveAll<IDeckRepository>();
            services.RemoveAll<IReviewLogRepository>();
            services.AddSingleton<IClock>(new FakeClock(nowUtc));
            services.AddSingleton<IOwnerSettings>(new FakeOwnerSettings(ownerSettings));
            services.AddScoped<ICalendarEventRepository>(_ => new FakeCalendarRepo(events));
            services.AddScoped<ISubjectLookup>(_ => new FakeSubjectLookup(subjects ?? new Dictionary<Guid, SubjectRef>()));
            services.AddSingleton<IStudyLogService>(new EmptyStudyLogService());
            services.AddScoped<IDeckRepository, EmptyDeckRepo>();
            services.AddScoped<IReviewLogRepository, EmptyReviewLogRepo>();
            services.AddScoped<IStudyTaskRepository, EmptyStudyTaskRepository>();
            configureExtraServices?.Invoke(services);
        }));

    private sealed record FakeClock(DateTime UtcNow) : IClock;

    private sealed class FakeOwnerSettings(OwnerSettingsDto dto) : IOwnerSettings
    {
        public Task<OwnerSettingsDto> GetAsync(CancellationToken cancellationToken) => Task.FromResult(dto);

        public Task<OwnerSettingsDto> UpdateAsync(UpdateOwnerSettingsRequest request, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }

    private sealed class FakeSubjectLookup(IReadOnlyDictionary<Guid, SubjectRef> subjects) : ISubjectLookup
    {
        public Task<bool> ExistsAsync(Guid subjectId, CancellationToken ct) => Task.FromResult(subjects.ContainsKey(subjectId));

        public Task<IReadOnlyDictionary<Guid, SubjectRef>> GetManyAsync(IEnumerable<Guid> ids, CancellationToken ct)
        {
            IReadOnlyDictionary<Guid, SubjectRef> result = ids.Distinct()
                .Where(subjects.ContainsKey)
                .ToDictionary(id => id, id => subjects[id]);
            return Task.FromResult(result);
        }
    }

    private sealed class FakeCalendarRepo(IReadOnlyList<CalendarEvent> events) : ICalendarEventRepository
    {
        public Task<IReadOnlyList<CalendarEvent>> ListInRangeAsync(DateTime rangeStartUtc, DateTime rangeEndUtc, CancellationToken cancellationToken)
        {
            IReadOnlyList<CalendarEvent> matched = events.Where(e => e.OverlapsRange(rangeStartUtc, rangeEndUtc)).ToList();
            return Task.FromResult(matched);
        }

        public Task<CalendarEvent?> FindAsync(Guid id, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<int> CountAsync(CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task AddAsync(CalendarEvent calendarEvent, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task UpdateAsync(CalendarEvent calendarEvent, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task DeleteAsync(CalendarEvent calendarEvent, CancellationToken cancellationToken) => throw new NotSupportedException();
    }

    private sealed class ThrowingCalendarEventRepository : ICalendarEventRepository
    {
        public Task<IReadOnlyList<CalendarEvent>> ListInRangeAsync(DateTime rangeStartUtc, DateTime rangeEndUtc, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("secret-calendar-failure");

        public Task<CalendarEvent?> FindAsync(Guid id, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<int> CountAsync(CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task AddAsync(CalendarEvent calendarEvent, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task UpdateAsync(CalendarEvent calendarEvent, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task DeleteAsync(CalendarEvent calendarEvent, CancellationToken cancellationToken) => throw new NotSupportedException();
    }

    private sealed class CancelingViewComponentHelper : IViewComponentHelper
    {
        public Task<IHtmlContent> InvokeAsync(string name, object? arguments) =>
            throw new OperationCanceledException("cancelled");

        public Task<IHtmlContent> InvokeAsync(Type componentType, object? arguments) =>
            throw new OperationCanceledException("cancelled");
    }

    private sealed class EmptyStudyLogService : IStudyLogService
    {
        private static readonly IReadOnlyDictionary<DateOnly, int> EmptyDays = new Dictionary<DateOnly, int>();

        public Task<IReadOnlyDictionary<DateOnly, int>> GetMinutesByDayAsync(DateOnly from, DateOnly toDay, CancellationToken ct) =>
            Task.FromResult(EmptyDays);

        public Task<RecordStudyLogResult> RecordAsync(RecordStudyLogRequest request, CancellationToken ct) =>
            throw new NotSupportedException();

        public Task<StudySummaryResult> GetSummaryAsync(DateOnly from, DateOnly toDay, StudyGroupBy groupBy, CancellationToken ct) =>
            throw new NotSupportedException();
    }

    private sealed class InMemoryLoggerProvider : ILoggerProvider
    {
        public ConcurrentQueue<(LogLevel Level, string Message)> Entries { get; } = new();

        public ILogger CreateLogger(string categoryName) => new EntryLogger(Entries);

        public void Dispose()
        {
        }

        private sealed class EntryLogger(ConcurrentQueue<(LogLevel Level, string Message)> entries) : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

            public bool IsEnabled(LogLevel logLevel) => true;

            public void Log<TState>(
                LogLevel logLevel,
                EventId eventId,
                TState state,
                Exception? exception,
                Func<TState, Exception?, string> formatter) =>
                entries.Enqueue((logLevel, formatter(state, exception)));
        }
    }
}

internal sealed class EmptyStudyTaskRepository : IStudyTaskRepository
{
    public Task<IReadOnlyList<StudyTask>> DueBeforeAsync(DateTime exclusiveEndUtc, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<StudyTask>>([]);

    public Task<StudyTaskPage> ListAsync(Guid? id, bool includeCompleted, int page, int size, CancellationToken ct) =>
        throw new NotSupportedException();
    public Task<IReadOnlyList<OpenTaskOptionDto>> ListOpenAsync(Guid? subjectId, int limit, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<OpenTaskOptionDto>>([]);
    public Task<StudyTask?> FindAsync(Guid id, CancellationToken ct) => throw new NotSupportedException();
    public Task<bool> AddWithinLimitAsync(StudyTask task, int limit, CancellationToken ct) => throw new NotSupportedException();
    public Task SaveAsync(CancellationToken ct) => throw new NotSupportedException();
    public Task DeleteAsync(StudyTask task, CancellationToken ct) => throw new NotSupportedException();
}

internal sealed class EmptyDeckRepo : IDeckRepository
{
    public Task<IReadOnlyList<Deck>> ListAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Deck>>([]);
    public Task<Deck?> FindAsync(Guid id, CancellationToken cancellationToken) => Task.FromResult<Deck?>(null);
    public Task<IReadOnlyDictionary<Guid, DeckCounts>> GetCountsByDeckAsync(DateTime nextLearningDayStartUtc, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyDictionary<Guid, DeckCounts>>(new Dictionary<Guid, DeckCounts>());
    public Task<DeckCounts> GetCountsAsync(Guid deckId, DateTime nextLearningDayStartUtc, CancellationToken cancellationToken) =>
        Task.FromResult(DeckCounts.Empty);
    public Task AddAsync(Deck deck, CancellationToken cancellationToken) => throw new NotSupportedException();
    public Task UpdateAsync(Deck deck, CancellationToken cancellationToken) => throw new NotSupportedException();
    public Task DeleteAsync(Deck deck, CancellationToken cancellationToken) => throw new NotSupportedException();
}

internal sealed class EmptyReviewLogRepo : IReviewLogRepository
{
    public Task<IReadOnlyList<Sm2DailyReviewEntry>> ListTodayEntriesByDeckAsync(Guid deckId, DateTime todayStartUtc, DateTime nextDayStartUtc, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Sm2DailyReviewEntry>>([]);
    public Task<IReadOnlyDictionary<Guid, IReadOnlyList<Sm2DailyReviewEntry>>> ListTodayEntriesByAllDecksAsync(DateTime todayStartUtc, DateTime nextDayStartUtc, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyDictionary<Guid, IReadOnlyList<Sm2DailyReviewEntry>>>(new Dictionary<Guid, IReadOnlyList<Sm2DailyReviewEntry>>());
    public Task<IReadOnlyList<Card>> ListDueCardsAsync(Guid deckId, DateTime nextLearningDayStartUtc, int take, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Card>>([]);
    public Task<IReadOnlyList<Card>> ListNewCardsAsync(Guid deckId, int take, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Card>>([]);
    public Task<IReadOnlyList<DateTime>> ListReviewedAtUtcAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<DateTime>>([]);
    public Task SaveReviewAsync(Card card, ReviewLog log, CancellationToken cancellationToken) => throw new NotSupportedException();
}

/// <summary>US-36 AC 8 (R1): hai khong gian an danh co lap du lieu tren trang Hom nay voi PostgreSQL that.</summary>
public sealed class TodayPageDatabaseIsolationTests(PostgresDatabaseFixture db) : IClassFixture<PostgresDatabaseFixture>
{
    private static readonly DateTime NowUtc = new(2026, 12, 7, 2, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Ac08_TwoAnonymousSpaces_SpaceBCannotSeeSpaceAsEventsOnTodayPage()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString).WithWebHostBuilder(builder =>
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IClock>();
                services.AddSingleton<IClock>(new FixedClock(NowUtc));
            }));
        using var client = TestSupport.NewClient(factory);

        var cookieA = await TestSupport.OpenNewSpaceAsync(client);
        var cookieB = await TestSupport.OpenNewSpaceAsync(client);
        var ownerA = Guid.ParseExact(cookieA, "N");

        await using (var ctx = db.CreateContext(ownerA, NowUtc))
        {
            ctx.Set<CalendarEvent>().Add(CalendarEvent.Create(
                "Lịch bí mật của không gian A",
                new DateTime(2026, 12, 7, 1, 0, 0, DateTimeKind.Utc),
                new DateTime(2026, 12, 7, 2, 0, 0, DateTimeKind.Utc)));
            await ctx.SaveChangesAsync();
        }

        using var resA = await TestSupport.SendAsync(client, HttpMethod.Get, "/", cookieA);
        using var resB = await TestSupport.SendAsync(client, HttpMethod.Get, "/", cookieB);

        Assert.Equal(HttpStatusCode.OK, resA.StatusCode);
        Assert.Equal(HttpStatusCode.OK, resB.StatusCode);

        var htmlA = await resA.Content.ReadAsStringAsync();
        var htmlB = await resB.Content.ReadAsStringAsync();

        Assert.Contains("Lịch bí mật của không gian A", htmlA, StringComparison.Ordinal);
        Assert.DoesNotContain("Lịch bí mật của không gian A", htmlB, StringComparison.Ordinal);
    }

    private sealed record FixedClock(DateTime UtcNow) : IClock;
}

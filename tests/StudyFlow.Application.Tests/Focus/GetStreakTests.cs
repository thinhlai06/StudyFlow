using StudyFlow.Application.Modules.Focus;
using StudyFlow.Application.Modules.Focus.Ports;
using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Domain.Modules.Focus;
using StudyFlow.Domain.SharedKernel;

namespace StudyFlow.Application.Tests.Focus;

public sealed class GetStreakTests
{
    private static readonly DateTime UtcNow = new(2026, 4, 15, 17, 30, 0, DateTimeKind.Utc);
    private static readonly DateOnly VietnamToday = LearningDay.From(UtcNow, "Asia/Ho_Chi_Minh").Date; // 2026-04-16

    [Fact]
    public async Task Ac01_EmptyLogs_ReturnsZeroStreakAndFullThresholdRemaining()
    {
        var logs = new FakeStudyLogs();
        var settings = new FakeSettings("Asia/Ho_Chi_Minh", dailyGoalMin: 60, streakThresholdMin: 10);
        var useCase = new GetStreak(logs, settings, new FakeClock(UtcNow));

        var overview = await useCase.ExecuteAsync(CancellationToken.None);

        Assert.Equal(new StreakDto(0, 0, 0, 10, 10, false), overview.Streak);
        Assert.Equal(60, overview.DailyGoalMin);
        Assert.Equal(7, overview.Last7Days.Count);
        Assert.All(overview.Last7Days, day => Assert.False(day.Reached));
        Assert.Equal(VietnamToday, overview.Last7Days[^1].Date);
    }

    [Fact]
    public async Task Ac03_ThreeDaysEndingYesterday_PreservesStreakAndComputesMinutesLeftUntilTodayReached()
    {
        var minutes = new Dictionary<DateOnly, int>
        {
            [VietnamToday.AddDays(-3)] = 15,
            [VietnamToday.AddDays(-2)] = 10,
            [VietnamToday.AddDays(-1)] = 20,
            [VietnamToday] = 4,
        };
        var logs = new FakeStudyLogs(minutes);
        var settings = new FakeSettings("Asia/Ho_Chi_Minh", dailyGoalMin: 60, streakThresholdMin: 10);
        var useCase = new GetStreak(logs, settings, new FakeClock(UtcNow));

        var before = await useCase.ExecuteAsync(CancellationToken.None);
        Assert.Equal(new StreakDto(3, 3, 4, 10, 6, false), before.Streak);

        minutes[VietnamToday] = 10;
        var reached = await useCase.ExecuteAsync(CancellationToken.None);
        Assert.Equal(new StreakDto(4, 4, 10, 10, 0, true), reached.Streak);
    }

    [Fact]
    public async Task Ac05And08_MinutesAboveThreshold_ClampsMinutesLeftToZero()
    {
        var logs = new FakeStudyLogs(new Dictionary<DateOnly, int> { [VietnamToday] = 25 });
        var settings = new FakeSettings("Asia/Ho_Chi_Minh", dailyGoalMin: 60, streakThresholdMin: 10);
        var useCase = new GetStreak(logs, settings, new FakeClock(UtcNow));

        var overview = await useCase.ExecuteAsync(CancellationToken.None);

        Assert.Equal(new StreakDto(1, 1, 25, 10, 0, true), overview.Streak);
    }

    [Fact]
    public async Task Ac07_ThresholdIncrease_RecalculatesStreakImmediately()
    {
        var logs = new FakeStudyLogs(new Dictionary<DateOnly, int>
        {
            [VietnamToday.AddDays(-2)] = 15,
            [VietnamToday.AddDays(-1)] = 15,
            [VietnamToday] = 15,
        });
        var settings = new FakeSettings("Asia/Ho_Chi_Minh", dailyGoalMin: 60, streakThresholdMin: 10);
        var useCase = new GetStreak(logs, settings, new FakeClock(UtcNow));

        var atTen = await useCase.ExecuteAsync(CancellationToken.None);
        Assert.Equal(new StreakDto(3, 3, 15, 10, 0, true), atTen.Streak);

        settings.StreakThresholdMin = 30;
        var atThirty = await useCase.ExecuteAsync(CancellationToken.None);
        Assert.Equal(new StreakDto(0, 0, 15, 30, 15, false), atThirty.Streak);
    }

    [Fact]
    public async Task Ac06_QueriesStudyLogsUpToTodayInOwnerTimeZone()
    {
        var logs = new FakeStudyLogs();
        var settings = new FakeSettings("America/New_York", dailyGoalMin: 45, streakThresholdMin: 10);
        var useCase = new GetStreak(logs, settings, new FakeClock(UtcNow));
        var expectedToday = LearningDay.From(UtcNow, "America/New_York").Date; // 2026-04-15 (13:30 EDT)

        await useCase.ExecuteAsync(CancellationToken.None);

        var range = Assert.Single(logs.RequestedRanges);
        Assert.Equal((new DateOnly(2000, 1, 1), expectedToday), range);
    }

    private sealed record FakeClock(DateTime UtcNow) : IClock;

    private sealed class FakeSettings(string timeZone, int dailyGoalMin, int streakThresholdMin) : IOwnerSettings
    {
        public string TimeZone { get; set; } = timeZone;
        public int DailyGoalMin { get; set; } = dailyGoalMin;
        public int StreakThresholdMin { get; set; } = streakThresholdMin;

        public Task<OwnerSettingsDto> GetAsync(CancellationToken cancellationToken) =>
            Task.FromResult(new OwnerSettingsDto(null, TimeZone, DailyGoalMin, StreakThresholdMin));

        public Task<OwnerSettingsDto> UpdateAsync(UpdateOwnerSettingsRequest request, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }

    private sealed class FakeStudyLogs(IReadOnlyDictionary<DateOnly, int>? minutesByDay = null) : IStudyLogService
    {
        private readonly IReadOnlyDictionary<DateOnly, int> data = minutesByDay ?? new Dictionary<DateOnly, int>();

        public List<(DateOnly From, DateOnly To)> RequestedRanges { get; } = [];

        public Task<IReadOnlyDictionary<DateOnly, int>> GetMinutesByDayAsync(DateOnly from, DateOnly toDay, CancellationToken ct)
        {
            RequestedRanges.Add((from, toDay));
            return Task.FromResult(data);
        }

        public Task<RecordStudyLogResult> RecordAsync(RecordStudyLogRequest request, CancellationToken ct) =>
            throw new NotSupportedException();

        public Task<StudySummaryResult> GetSummaryAsync(DateOnly from, DateOnly toDay, StudyGroupBy groupBy, CancellationToken ct) =>
            throw new NotSupportedException();
    }
}

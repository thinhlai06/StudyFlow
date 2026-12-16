using StudyFlow.Application.Modules.Focus;
using StudyFlow.Application.Modules.Focus.Ports;
using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Domain.Modules.Focus;

namespace StudyFlow.Application.Tests.Focus;

public sealed class GetSummaryTests
{
    private static readonly DateOnly SpringChangeDay = new(2026, 3, 8);

    [Fact]
    public async Task Ac05_SummaryUsesOwnerTimeZoneAndExclusiveUtcEndOnTheShortDay()
    {
        var localStartUtc = Utc(8, 5);
        var nextMidnightUtc = Utc(9, 4);
        var repository = new FakeStudyLogRepository(
            new(localStartUtc.AddMinutes(-1), 5, null), new(localStartUtc, 10, null),
            new(nextMidnightUtc.AddMinutes(-1), 15, null), new(nextMidnightUtc, 20, null));
        var settings = new FakeStudyLogOwnerSettings("America/New_York");
        var service = CreateService(repository, settings);

        var result = await service.GetSummaryAsync(SpringChangeDay, SpringChangeDay, StudyGroupBy.Day,
            CancellationToken.None);

        Assert.Equal((localStartUtc, (DateTime?)nextMidnightUtc), Assert.Single(repository.RequestedRanges));
        Assert.Equal(1, settings.ReadCount);
        Assert.Equal(StudyGroupBy.Day, result.GroupBy);
        Assert.Equal(new StudyMinutes("2026-03-08", 25), Assert.Single(result.Items));
        Assert.Equal(25, result.TotalMinutes);
    }

    [Fact]
    public async Task Ac05_GetMinutesByDayOmitsDaysWithoutSessionsInTheOwnerTimeZone()
    {
        var repository = new FakeStudyLogRepository(new StudyLogSample(Utc(8, 17), 20, null));
        var service = CreateService(repository, new FakeStudyLogOwnerSettings("Asia/Ho_Chi_Minh"));
        var nextDay = SpringChangeDay.AddDays(1);

        var minutes = await service.GetMinutesByDayAsync(SpringChangeDay, nextDay, CancellationToken.None);

        Assert.Equal(new KeyValuePair<DateOnly, int>(nextDay, 20), Assert.Single(minutes));
        Assert.Equal((Utc(7, 17), (DateTime?)Utc(9, 17)), Assert.Single(repository.RequestedRanges));
    }

    [Fact]
    public async Task Ac07_RejectsReversedRangesBeforeReadingSettingsOrSessions()
    {
        var repository = new FakeStudyLogRepository();
        var settings = new FakeStudyLogOwnerSettings("Asia/Ho_Chi_Minh");
        var service = CreateService(repository, settings);
        var earlierDay = SpringChangeDay.AddDays(-1);

        var summaryError = await Assert.ThrowsAsync<ValidationFailedException>(() =>
            service.GetSummaryAsync(SpringChangeDay, earlierDay, StudyGroupBy.Day, CancellationToken.None));
        var dailyError = await Assert.ThrowsAsync<ValidationFailedException>(() =>
            service.GetMinutesByDayAsync(SpringChangeDay, earlierDay, CancellationToken.None));

        Assert.Equal("to", Assert.Single(summaryError.Errors).Key);
        Assert.Equal("to", Assert.Single(dailyError.Errors).Key);
        Assert.Equal(0, settings.ReadCount);
        Assert.Empty(repository.RequestedRanges);
    }

    private static StudyLogService CreateService(FakeStudyLogRepository repository, FakeStudyLogOwnerSettings settings) =>
        new(repository, new FakeStudyLogSubjectLookup(), settings, new FakeStudyLogClock(Utc(9, 12)), new FakeStudyLogTaskLookup());

    private static DateTime Utc(int day, int hour) => new(2026, 3, day, hour, 0, 0, DateTimeKind.Utc);
}

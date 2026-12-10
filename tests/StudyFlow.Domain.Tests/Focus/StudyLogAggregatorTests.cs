using StudyFlow.Domain.Modules.Focus;

namespace StudyFlow.Domain.Tests.Focus;

public sealed class StudyLogAggregatorTests
{
    private static readonly TimeZoneInfo Vietnam = TimeZoneInfo.FindSystemTimeZoneById("Asia/Ho_Chi_Minh");
    private static readonly TimeZoneInfo NewYork = TimeZoneInfo.FindSystemTimeZoneById("America/New_York");

    [Fact]
    public void Ac05_SumByLearningDaySeparatesLocalMidnightAndUsesTheEndingDay()
    {
        var beforeMidnight = Utc(1, 4, 16, 59);
        var atMidnight = beforeMidnight.AddMinutes(1);
        // These 20 minutes span 23:50 to 00:10 local time.
        var crossMidnightEnd = atMidnight.AddMinutes(10);

        var minutes = StudyLogAggregator.SumByLearningDay(
            [new(beforeMidnight, 5, null), new(atMidnight, 10, null), new(crossMidnightEnd, 20, null)],
            Vietnam);

        Assert.Equal(2, minutes.Count);
        Assert.Equal(5, minutes[new DateOnly(2026, 1, 4)]);
        Assert.Equal(30, minutes[new DateOnly(2026, 1, 5)]);
        Assert.DoesNotContain(new DateOnly(2026, 1, 6), minutes.Keys);
    }

    [Fact]
    public void Ac05_SumByLearningDayUsesTheSelectedZoneAcrossTheSpringClockChange()
    {
        StudyLogSample[] sessions =
        [
            new(Utc(3, 8, 4, 59), 5, null),  // 23:59 EST on March 7
            new(Utc(3, 8, 5, 0), 10, null),  // 00:00 EST on March 8
            new(Utc(3, 9, 3, 59), 15, null), // 23:59 EDT on March 8
            new(Utc(3, 9, 4, 0), 20, null),  // 00:00 EDT on March 9
        ];

        var vietnam = StudyLogAggregator.SumByLearningDay(sessions, Vietnam);
        Assert.Equal(2, vietnam.Count);
        Assert.Equal(15, vietnam[new DateOnly(2026, 3, 8)]);
        Assert.Equal(35, vietnam[new DateOnly(2026, 3, 9)]);

        var newYork = StudyLogAggregator.SumByLearningDay(sessions, NewYork);
        Assert.Equal(3, newYork.Count);
        Assert.Equal(5, newYork[new DateOnly(2026, 3, 7)]);
        Assert.Equal(25, newYork[new DateOnly(2026, 3, 8)]);
        Assert.Equal(20, newYork[new DateOnly(2026, 3, 9)]);
    }

    [Fact]
    public void Ac05_SumByLearningDayIncludesBothOccurrencesOfTheRepeatedFallHour()
    {
        var minutes = StudyLogAggregator.SumByLearningDay(
            [new(Utc(11, 1, 5, 30), 10, null), new(Utc(11, 1, 6, 30), 15, null)],
            NewYork);

        Assert.Equal(new KeyValuePair<DateOnly, int>(new DateOnly(2026, 11, 1), 25), Assert.Single(minutes));
    }

    [Fact]
    public void Ac06_SumByWeekPlacesSundayInTheWeekStartingOnThePreviousMonday()
    {
        var monday = new DateOnly(2025, 12, 29);
        var sunday = new DateOnly(2026, 1, 4);
        var nextMonday = new DateOnly(2026, 1, 5);
        var dailyMinutes = new Dictionary<DateOnly, int> { [monday] = 5, [sunday] = 20, [nextMonday] = 30 };

        var weeks = StudyLogAggregator.SumByWeek(dailyMinutes);

        Assert.Equal(2, weeks.Count);
        Assert.Equal(25, weeks[monday]);
        Assert.Equal(30, weeks[nextMonday]);
    }

    [Fact]
    public void Ac06_SumBySubjectUsesLowercaseKeysAndGroupsUnassignedSessions()
    {
        var subject = Guid.Parse("ABCDEF00-0000-0000-0000-000000000001");
        var time = Utc(1, 4, 14, 0);

        var minutes = StudyLogAggregator.SumBySubject(
            [new(time, 5, subject), new(time, 20, null), new(time, 10, subject)]);

        Assert.Equal(2, minutes.Count);
        Assert.Equal(15, minutes["abcdef00-0000-0000-0000-000000000001"]);
        Assert.Equal(20, minutes[string.Empty]);
    }

    [Fact]
    public void Ac06_EmptyInputProducesNoGroups()
    {
        var minutes = StudyLogAggregator.SumByLearningDay([], Vietnam);

        Assert.Empty(minutes);
        Assert.Empty(StudyLogAggregator.SumByWeek(minutes));
        Assert.Empty(StudyLogAggregator.SumBySubject([]));
    }

    private static DateTime Utc(int month, int day, int hour, int minute) =>
        new(2026, month, day, hour, minute, 0, DateTimeKind.Utc);
}

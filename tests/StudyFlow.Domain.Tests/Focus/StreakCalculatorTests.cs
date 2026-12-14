using StudyFlow.Domain.Modules.Focus;
using StudyFlow.Domain.SharedKernel;

namespace StudyFlow.Domain.Tests.Focus;

public sealed class StreakCalculatorTests
{
    private static readonly DateOnly Today = new(2026, 4, 15);
    private static readonly TimeZoneInfo Vietnam = TimeZoneInfo.FindSystemTimeZoneById("Asia/Ho_Chi_Minh");
    private static readonly TimeZoneInfo NewYork = TimeZoneInfo.FindSystemTimeZoneById("America/New_York");

    [Fact]
    public void Ac01_EmptyInput_ReturnsZeroStreaksAndNotReached()
    {
        var fromDays = StreakCalculator.Calculate([], Today);
        var fromMinutes = StreakCalculator.Calculate(new Dictionary<DateOnly, int>(), Today, thresholdMin: 10);

        Assert.Equal(new StreakResult(0, 0, false), fromDays);
        Assert.Equal(new StreakResult(0, 0, false), fromMinutes);
    }

    [Fact]
    public void Ac02_FirstDayReachingThreshold_ReturnsStreakOfOne()
    {
        var result = StreakCalculator.Calculate([Today], Today);

        Assert.Equal(new StreakResult(1, 1, true), result);
    }

    [Fact]
    public void Ac03_ThreeConsecutiveDaysEndingYesterday_KeepsCurrentAtThreeUntilTodayReached()
    {
        DateOnly[] daysBeforeToday = [Today.AddDays(-3), Today.AddDays(-2), Today.AddDays(-1)];

        var beforeToday = StreakCalculator.Calculate(daysBeforeToday, Today);
        var withToday = StreakCalculator.Calculate([.. daysBeforeToday, Today], Today);

        Assert.Equal(new StreakResult(3, 3, false), beforeToday);
        Assert.Equal(new StreakResult(4, 4, true), withToday);
    }

    [Fact]
    public void Ac04_GapInPast_ResetsCurrentAndPreservesLongest()
    {
        DateOnly[] days =
        [
            Today.AddDays(-14), Today.AddDays(-13), Today.AddDays(-12), Today.AddDays(-11), Today.AddDays(-10),
            Today.AddDays(-1), Today,
        ];

        var result = StreakCalculator.Calculate(days, Today);

        Assert.Equal(new StreakResult(2, 5, true), result);
    }

    [Fact]
    public void Ac04_PastStreakOnly_ReturnsZeroCurrentAndPreservesPastLongest()
    {
        DateOnly[] days = [Today.AddDays(-6), Today.AddDays(-5), Today.AddDays(-4), Today.AddDays(-3)];

        var result = StreakCalculator.Calculate(days, Today);

        Assert.Equal(new StreakResult(0, 4, false), result);
    }

    [Fact]
    public void FutureDays_AreIgnoredInBothOverloads()
    {
        DateOnly[] days = [Today.AddDays(-1), Today, Today.AddDays(1), Today.AddDays(2), Today.AddDays(3)];
        var minutes = new Dictionary<DateOnly, int>
        {
            [Today.AddDays(-1)] = 15,
            [Today] = 10,
            [Today.AddDays(1)] = 60,
            [Today.AddDays(2)] = 60,
            [Today.AddDays(3)] = 60,
        };

        Assert.Equal(new StreakResult(2, 2, true), StreakCalculator.Calculate(days, Today));
        Assert.Equal(new StreakResult(2, 2, true), StreakCalculator.Calculate(minutes, Today, 10));

        DateOnly[] futureOnly = [Today.AddDays(1), Today.AddDays(2)];
        var futureOnlyMinutes = new Dictionary<DateOnly, int>
        {
            [Today.AddDays(1)] = 60,
            [Today.AddDays(2)] = 60,
        };
        Assert.Equal(new StreakResult(0, 0, false), StreakCalculator.Calculate(futureOnly, Today));
        Assert.Equal(new StreakResult(0, 0, false), StreakCalculator.Calculate(futureOnlyMinutes, Today, 10));
    }

    [Fact]
    public void DateOnlyMinValue_DoesNotThrowWhenYesterdayDoesNotExist()
    {
        var minDay = DateOnly.MinValue;

        Assert.Equal(new StreakResult(0, 0, false), StreakCalculator.Calculate([], minDay));
        Assert.Equal(new StreakResult(1, 1, true), StreakCalculator.Calculate([minDay], minDay));
        var recent = StreakCalculator.GetRecentDays(new Dictionary<DateOnly, int> { [minDay] = 10 }, minDay, 10);
        Assert.Equal([new StreakDayStatus(minDay, true)], recent);
    }

    [Fact]
    public void Ac05And07_MinutesOverload_ChecksInclusiveThresholdAndRecalculatesOnThresholdChange()
    {
        var minutes = new Dictionary<DateOnly, int>
        {
            [Today.AddDays(-2)] = 30,
            [Today.AddDays(-1)] = 10,
            [Today] = 25,
        };

        var atTen = StreakCalculator.Calculate(minutes, Today, thresholdMin: 10);
        var atThirty = StreakCalculator.Calculate(minutes, Today, thresholdMin: 30);

        Assert.Equal(new StreakResult(3, 3, true), atTen);
        Assert.Equal(new StreakResult(0, 1, false), atThirty);
    }

    [Fact]
    public void Ac06_MidnightAndTimeZoneChange_AssignsSessionsToLocalLearningDays()
    {
        // 2026-04-14 23:59 +07:00 = 16:59 UTC; 2026-04-15 00:00 +07:00 = 17:00 UTC.
        var beforeLocalMidnight = new DateTime(2026, 4, 14, 16, 59, 0, DateTimeKind.Utc);
        var atLocalMidnight = new DateTime(2026, 4, 14, 17, 0, 0, DateTimeKind.Utc);

        StudyLogSample[] sessions =
        [
            new(beforeLocalMidnight, 10, null),
            new(atLocalMidnight, 10, null),
        ];

        var vietnamMinutes = StudyLogAggregator.SumByLearningDay(sessions, Vietnam);
        var vietnamToday = LearningDay.From(atLocalMidnight, Vietnam).Date;
        var vietnamStreak = StreakCalculator.Calculate(vietnamMinutes, vietnamToday, thresholdMin: 10);

        // In New York (EDT -04:00), 16:59 UTC and 17:00 UTC are both 12:59 and 13:00 on 2026-04-14.
        var newYorkMinutes = StudyLogAggregator.SumByLearningDay(sessions, NewYork);
        var newYorkToday = LearningDay.From(atLocalMidnight, NewYork).Date;
        var newYorkStreak = StreakCalculator.Calculate(newYorkMinutes, newYorkToday, thresholdMin: 10);

        Assert.Equal(new DateOnly(2026, 4, 15), vietnamToday);
        Assert.Equal(new StreakResult(2, 2, true), vietnamStreak);
        Assert.Equal(new DateOnly(2026, 4, 14), newYorkToday);
        Assert.Equal(new StreakResult(1, 1, true), newYorkStreak);
    }

    [Fact]
    public void GetRecentDays_ReturnsSevenDaysAscendingWithReachedFlags()
    {
        var minutes = new Dictionary<DateOnly, int>
        {
            [Today.AddDays(-6)] = 10,
            [Today.AddDays(-4)] = 9,
            [Today.AddDays(-1)] = 15,
            [Today] = 20,
            [Today.AddDays(1)] = 30,
        };

        var recent = StreakCalculator.GetRecentDays(minutes, Today, thresholdMin: 10);

        Assert.Equal(7, recent.Count);
        Assert.Equal(
            [
                new StreakDayStatus(Today.AddDays(-6), true),
                new StreakDayStatus(Today.AddDays(-5), false),
                new StreakDayStatus(Today.AddDays(-4), false),
                new StreakDayStatus(Today.AddDays(-3), false),
                new StreakDayStatus(Today.AddDays(-2), false),
                new StreakDayStatus(Today.AddDays(-1), true),
                new StreakDayStatus(Today, true),
            ],
            recent);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void InvalidThresholdOrDays_ThrowsArgumentOutOfRangeException(int invalid)
    {
        var empty = new Dictionary<DateOnly, int>();

        Assert.Throws<ArgumentOutOfRangeException>(() => StreakCalculator.Calculate(empty, Today, invalid));
        Assert.Throws<ArgumentOutOfRangeException>(() => StreakCalculator.GetRecentDays(empty, Today, invalid));
        Assert.Throws<ArgumentOutOfRangeException>(() => StreakCalculator.GetRecentDays(empty, Today, 10, invalid));
    }
}

using StudyFlow.Domain.Modules.Cards;
using StudyFlow.Domain.SharedKernel;

namespace StudyFlow.Domain.Tests.Cards;

/// <summary>US-24a AC 1-6, 8: Sm2Scheduler.Review va Sm2Scheduler.PreviewIntervals.</summary>
public sealed class Sm2SchedulerTests
{
    private static readonly TimeZoneInfo VietnamZone = TimeZoneInfo.FindSystemTimeZoneById("Asia/Ho_Chi_Minh");
    private static readonly DateTime SampleNowUtc = new(2026, 12, 10, 10, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData(ReviewGrade.Again, 1, 2.30, 0, 1, CardState.Learning, true)]
    [InlineData(ReviewGrade.Hard, 1, 2.35, 1, 0, CardState.Review, false)]
    [InlineData(ReviewGrade.Good, 1, 2.50, 1, 0, CardState.Review, false)]
    [InlineData(ReviewGrade.Easy, 4, 2.65, 1, 0, CardState.Review, false)]
    public void Ac1_NewCard_GradesProduceExpectedIntervalEaseRepsLapsesStateAndRequeue(
        ReviewGrade grade,
        int expectedInterval,
        double expectedEase,
        int expectedReps,
        int expectedLapses,
        CardState expectedState,
        bool expectedRequeue)
    {
        var state = new Sm2State(CardState.New, Card.InitialEase, 0, 0, 0);

        var result = Sm2Scheduler.Review(state, grade, SampleNowUtc, VietnamZone);

        Assert.Equal(expectedInterval, result.IntervalDays);
        Assert.Equal((decimal)expectedEase, result.Ease);
        Assert.Equal(expectedReps, result.Reps);
        Assert.Equal(expectedLapses, result.Lapses);
        Assert.Equal(expectedState, result.State);
        Assert.Equal(expectedRequeue, result.Requeue);
        Assert.Equal(DateTimeKind.Utc, result.DueAtUtc.Kind);
    }

    [Theory]
    [InlineData(ReviewGrade.Again, 1, 2.30, 0, 1, CardState.Learning, true)]
    [InlineData(ReviewGrade.Hard, 1, 2.35, 2, 0, CardState.Review, false)]
    [InlineData(ReviewGrade.Good, 6, 2.50, 2, 0, CardState.Review, false)]
    [InlineData(ReviewGrade.Easy, 7, 2.65, 2, 0, CardState.Review, false)]
    public void Ac2_Reps1Interval1_GradesProduceExpectedSchedule(
        ReviewGrade grade,
        int expectedInterval,
        double expectedEase,
        int expectedReps,
        int expectedLapses,
        CardState expectedState,
        bool expectedRequeue)
    {
        var state = new Sm2State(CardState.Review, 2.50m, 1, 1, 0);

        var result = Sm2Scheduler.Review(state, grade, SampleNowUtc, VietnamZone);

        Assert.Equal(expectedInterval, result.IntervalDays);
        Assert.Equal((decimal)expectedEase, result.Ease);
        Assert.Equal(expectedReps, result.Reps);
        Assert.Equal(expectedLapses, result.Lapses);
        Assert.Equal(expectedState, result.State);
        Assert.Equal(expectedRequeue, result.Requeue);
    }

    [Theory]
    [InlineData(ReviewGrade.Again, 1, 2.30, 0, 3, CardState.Learning, true)]
    [InlineData(ReviewGrade.Hard, 7, 2.35, 3, 2, CardState.Review, false)]
    [InlineData(ReviewGrade.Good, 15, 2.50, 3, 2, CardState.Review, false)]
    [InlineData(ReviewGrade.Easy, 20, 2.65, 3, 2, CardState.Review, false)]
    public void Ac3_Reps2Interval6_GradesProduceExpectedSchedule(
        ReviewGrade grade,
        int expectedInterval,
        double expectedEase,
        int expectedReps,
        int expectedLapses,
        CardState expectedState,
        bool expectedRequeue)
    {
        var state = new Sm2State(CardState.Review, 2.50m, 6, 2, 2);

        var result = Sm2Scheduler.Review(state, grade, SampleNowUtc, VietnamZone);

        Assert.Equal(expectedInterval, result.IntervalDays);
        Assert.Equal((decimal)expectedEase, result.Ease);
        Assert.Equal(expectedReps, result.Reps);
        Assert.Equal(expectedLapses, result.Lapses);
        Assert.Equal(expectedState, result.State);
        Assert.Equal(expectedRequeue, result.Requeue);
    }

    [Fact]
    public void Ac4_EaseFloorClampedAt130_AndLapsesIncrementOnlyOnAgain()
    {
        var state = new Sm2State(CardState.Review, 1.40m, 10, 2, 1);

        var afterAgain1 = Sm2Scheduler.Review(state, ReviewGrade.Again, SampleNowUtc, VietnamZone);
        Assert.Equal(1.30m, afterAgain1.Ease);
        Assert.Equal(2, afterAgain1.Lapses);
        Assert.Equal(0, afterAgain1.Reps);

        var current = new Sm2State(afterAgain1.State, afterAgain1.Ease, afterAgain1.IntervalDays, afterAgain1.Reps, afterAgain1.Lapses);
        var afterAgain2 = Sm2Scheduler.Review(current, ReviewGrade.Again, SampleNowUtc, VietnamZone);
        Assert.Equal(1.30m, afterAgain2.Ease);
        Assert.Equal(3, afterAgain2.Lapses);

        current = new Sm2State(afterAgain2.State, afterAgain2.Ease, afterAgain2.IntervalDays, afterAgain2.Reps, afterAgain2.Lapses);
        var afterHard1 = Sm2Scheduler.Review(current, ReviewGrade.Hard, SampleNowUtc, VietnamZone);
        Assert.Equal(1.30m, afterHard1.Ease);
        Assert.Equal(3, afterHard1.Lapses);
        Assert.Equal(1, afterHard1.Reps);

        current = new Sm2State(afterHard1.State, afterHard1.Ease, afterHard1.IntervalDays, afterHard1.Reps, afterHard1.Lapses);
        var afterHard2 = Sm2Scheduler.Review(current, ReviewGrade.Hard, SampleNowUtc, VietnamZone);
        Assert.Equal(1.30m, afterHard2.Ease);
        Assert.Equal(3, afterHard2.Lapses);
        Assert.Equal(2, afterHard2.Reps);

        current = new Sm2State(afterHard2.State, afterHard2.Ease, afterHard2.IntervalDays, afterHard2.Reps, afterHard2.Lapses);
        var afterAgain3 = Sm2Scheduler.Review(current, ReviewGrade.Again, SampleNowUtc, VietnamZone);
        Assert.Equal(1.30m, afterAgain3.Ease);
        Assert.Equal(4, afterAgain3.Lapses);
    }

    [Fact]
    public void Ac5_VietnamMidnightBoundary_2359And0000ProduceConsecutiveLocalMidnights()
    {
        var newCard = new Sm2State(CardState.New, Card.InitialEase, 0, 0, 0);

        // 2026-12-10 23:59 Asia/Ho_Chi_Minh = 2026-12-10 16:59 UTC -> due 2026-12-11 00:00 local = 2026-12-10 17:00 UTC.
        var at2359Local = new DateTime(2026, 12, 10, 16, 59, 0, DateTimeKind.Utc);
        var result2359 = Sm2Scheduler.Review(newCard, ReviewGrade.Good, at2359Local, VietnamZone);
        Assert.Equal(new DateTime(2026, 12, 10, 17, 0, 0, DateTimeKind.Utc), result2359.DueAtUtc);

        // 2026-12-11 00:00 Asia/Ho_Chi_Minh = 2026-12-10 17:00 UTC -> due 2026-12-12 00:00 local = 2026-12-11 17:00 UTC.
        var at0000Local = new DateTime(2026, 12, 10, 17, 0, 0, DateTimeKind.Utc);
        var result0000 = Sm2Scheduler.Review(newCard, ReviewGrade.Good, at0000Local, VietnamZone);
        Assert.Equal(new DateTime(2026, 12, 11, 17, 0, 0, DateTimeKind.Utc), result0000.DueAtUtc);
    }

    [Fact]
    public void Ac5_DstTransitions_NewYorkSpringForwardAndFallBack_UseExactLocalMidnight()
    {
        var newYork = TimeZoneInfo.FindSystemTimeZoneById("America/New_York");
        var newCard = new Sm2State(CardState.New, Card.InitialEase, 0, 0, 0);

        // 2026-03-07 23:00 EST (2026-03-08 04:00 UTC) + 1 day -> 2026-03-08 00:00 EST = 2026-03-08 05:00 UTC.
        var beforeSpring = Sm2Scheduler.Review(newCard, ReviewGrade.Good, new DateTime(2026, 3, 8, 4, 0, 0, DateTimeKind.Utc), newYork);
        Assert.Equal(new DateTime(2026, 3, 8, 5, 0, 0, DateTimeKind.Utc), beforeSpring.DueAtUtc);

        // 2026-03-08 12:00 EDT (2026-03-08 16:00 UTC) + 1 day -> 2026-03-09 00:00 EDT = 2026-03-09 04:00 UTC.
        var onSpringDay = Sm2Scheduler.Review(newCard, ReviewGrade.Good, new DateTime(2026, 3, 8, 16, 0, 0, DateTimeKind.Utc), newYork);
        Assert.Equal(new DateTime(2026, 3, 9, 4, 0, 0, DateTimeKind.Utc), onSpringDay.DueAtUtc);

        // 2026-11-01 12:00 EST (2026-11-01 17:00 UTC) + 1 day -> 2026-11-02 00:00 EST = 2026-11-02 05:00 UTC.
        var onFallBackDay = Sm2Scheduler.Review(newCard, ReviewGrade.Good, new DateTime(2026, 11, 1, 17, 0, 0, DateTimeKind.Utc), newYork);
        Assert.Equal(new DateTime(2026, 11, 2, 5, 0, 0, DateTimeKind.Utc), onFallBackDay.DueAtUtc);
    }

    [Fact]
    public void Ac5_DstSkippedAndAmbiguousMidnight_MatchesLearningDayStartUtc()
    {
        var newCard = new Sm2State(CardState.New, Card.InitialEase, 0, 0, 0);

        // Sao Paulo 2018-11-03 + 1 day -> 2018-11-04 where 00:00 was skipped (starts at 01:00 UTC-2 = 03:00 UTC).
        var saoPaulo = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");
        var saoPauloResult = Sm2Scheduler.Review(newCard, ReviewGrade.Good, new DateTime(2018, 11, 3, 15, 0, 0, DateTimeKind.Utc), saoPaulo);
        Assert.Equal(new LearningDay(new DateOnly(2018, 11, 4)).StartUtc(saoPaulo), saoPauloResult.DueAtUtc);
        Assert.Equal(new DateTime(2018, 11, 4, 3, 0, 0, DateTimeKind.Utc), saoPauloResult.DueAtUtc);

        // Havana 2026-10-31 + 1 day -> 2026-11-01 where 00:00 occurs twice (first occurrence is UTC-4 = 04:00 UTC).
        var havana = TimeZoneInfo.FindSystemTimeZoneById("America/Havana");
        var havanaResult = Sm2Scheduler.Review(newCard, ReviewGrade.Good, new DateTime(2026, 10, 31, 15, 0, 0, DateTimeKind.Utc), havana);
        Assert.Equal(new LearningDay(new DateOnly(2026, 11, 1)).StartUtc(havana), havanaResult.DueAtUtc);
        Assert.Equal(new DateTime(2026, 11, 1, 4, 0, 0, DateTimeKind.Utc), havanaResult.DueAtUtc);
    }

    [Fact]
    public void Ac6_PreviewIntervals_MatchesReviewForAllGradesAndRespectsOrderingAcrossGrid()
    {
        int[] repsList = [0, 1, 2, 5];
        int[] intervals = [0, 1, 4, 6, 10, 30_000, 36_500];
        decimal[] eases = [1.30m, 1.50m, 2.50m, 3.50m];

        foreach (var reps in repsList)
        {
            foreach (var interval in intervals)
            {
                foreach (var ease in eases)
                {
                    var cardState = reps == 0 ? CardState.New : CardState.Review;
                    var state = new Sm2State(cardState, ease, interval, reps, 0);

                    var preview = Sm2Scheduler.PreviewIntervals(state);

                    Assert.Equal(Sm2Scheduler.Review(state, ReviewGrade.Again, SampleNowUtc, VietnamZone).IntervalDays, preview.AgainDays);
                    Assert.Equal(Sm2Scheduler.Review(state, ReviewGrade.Hard, SampleNowUtc, VietnamZone).IntervalDays, preview.HardDays);
                    Assert.Equal(Sm2Scheduler.Review(state, ReviewGrade.Good, SampleNowUtc, VietnamZone).IntervalDays, preview.GoodDays);
                    Assert.Equal(Sm2Scheduler.Review(state, ReviewGrade.Easy, SampleNowUtc, VietnamZone).IntervalDays, preview.EasyDays);

                    Assert.Equal(1, preview.AgainDays);
                    Assert.InRange(preview.HardDays, 1, 36_500);
                    Assert.InRange(preview.GoodDays, 1, 36_500);
                    Assert.InRange(preview.EasyDays, 1, 36_500);

                    Assert.True(preview.HardDays <= preview.GoodDays, $"Expected Hard ({preview.HardDays}) <= Good ({preview.GoodDays}) for reps={reps}, interval={interval}, ease={ease}");
                    if (preview.GoodDays == 36_500)
                    {
                        Assert.Equal(36_500, preview.EasyDays);
                    }
                    else
                    {
                        Assert.True(preview.GoodDays < preview.EasyDays, $"Expected Good ({preview.GoodDays}) < Easy ({preview.EasyDays}) for reps={reps}, interval={interval}, ease={ease}");
                    }
                }
            }
        }
    }

    [Fact]
    public void Ac6_CeilingClampAt36500_DoesNotOverflowAndCapsEasyAt36500()
    {
        var state = new Sm2State(CardState.Review, 2.50m, 30_000, 5, 0);

        var preview = Sm2Scheduler.PreviewIntervals(state);

        Assert.Equal(1, preview.AgainDays);
        Assert.Equal(36_000, preview.HardDays);
        Assert.Equal(36_500, preview.GoodDays);
        Assert.Equal(36_500, preview.EasyDays);
    }

    [Fact]
    public void Ac6_SyntheticReps1WithLargeInterval_StillSatisfiesHardLessOrEqualGoodLessThanEasy()
    {
        var state = new Sm2State(CardState.Review, 2.50m, 10, 1, 0);

        var preview = Sm2Scheduler.PreviewIntervals(state);

        Assert.Equal(6, preview.GoodDays);
        Assert.Equal(6, preview.HardDays);
        Assert.Equal(33, preview.EasyDays);
    }

    [Theory]
    [InlineData(DateTimeKind.Unspecified)]
    [InlineData(DateTimeKind.Local)]
    public void Ac8_NonUtcNowUtc_ThrowsArgumentException(DateTimeKind kind)
    {
        var state = new Sm2State(CardState.New, Card.InitialEase, 0, 0, 0);
        var nonUtc = new DateTime(2026, 12, 10, 10, 0, 0, kind);

        Assert.Throws<ArgumentException>(() => Sm2Scheduler.Review(state, ReviewGrade.Good, nonUtc, VietnamZone));
    }

    [Fact]
    public void Ac8_NullTimeZone_ThrowsArgumentNullException()
    {
        var state = new Sm2State(CardState.New, Card.InitialEase, 0, 0, 0);

        Assert.Throws<ArgumentNullException>(() => Sm2Scheduler.Review(state, ReviewGrade.Good, SampleNowUtc, null!));
    }

    [Theory]
    [InlineData((ReviewGrade)0)]
    [InlineData((ReviewGrade)5)]
    [InlineData((ReviewGrade)(-1))]
    public void Ac8_InvalidReviewGrade_ThrowsArgumentException(ReviewGrade invalidGrade)
    {
        var state = new Sm2State(CardState.New, Card.InitialEase, 0, 0, 0);

        Assert.ThrowsAny<ArgumentException>(() => Sm2Scheduler.Review(state, invalidGrade, SampleNowUtc, VietnamZone));
    }

    [Fact]
    public void Ac8_InvalidStateValues_ThrowArgumentException()
    {
        var lowEase = new Sm2State(CardState.New, 1.29m, 0, 0, 0);
        var negativeInterval = new Sm2State(CardState.New, 2.50m, -1, 0, 0);
        var negativeReps = new Sm2State(CardState.New, 2.50m, 0, -1, 0);
        var negativeLapses = new Sm2State(CardState.New, 2.50m, 0, 0, -1);
        var invalidCardState = new Sm2State((CardState)99, 2.50m, 0, 0, 0);

        Assert.ThrowsAny<ArgumentException>(() => Sm2Scheduler.Review(lowEase, ReviewGrade.Good, SampleNowUtc, VietnamZone));
        Assert.ThrowsAny<ArgumentException>(() => Sm2Scheduler.PreviewIntervals(lowEase));
        Assert.ThrowsAny<ArgumentException>(() => Sm2Scheduler.PreviewIntervals(negativeInterval));
        Assert.ThrowsAny<ArgumentException>(() => Sm2Scheduler.PreviewIntervals(negativeReps));
        Assert.ThrowsAny<ArgumentException>(() => Sm2Scheduler.PreviewIntervals(negativeLapses));
        Assert.ThrowsAny<ArgumentException>(() => Sm2Scheduler.PreviewIntervals(invalidCardState));
    }

    [Theory]
    [InlineData(CardState.New, 0, 0, 0)]
    [InlineData(CardState.Learning, 1, 0, 1)]
    [InlineData(CardState.Review, 6, 2, 0)]
    public void Ac10_AgainGrade_SetsDueAtUtcToNowUtc_InsideCurrentLearningDay(
        CardState initialState,
        int intervalDays,
        int reps,
        int lapses)
    {
        var state = new Sm2State(initialState, 2.50m, intervalDays, reps, lapses);
        // 2026-12-10 23:59 Asia/Ho_Chi_Minh = 2026-12-10 16:59 UTC (1 phut truoc ngay hoc ke tiep).
        var at2359Local = new DateTime(2026, 12, 10, 16, 59, 0, DateTimeKind.Utc);
        var nextLearningDayStartUtc = new LearningDay(new DateOnly(2026, 12, 11)).StartUtc(VietnamZone);

        var result = Sm2Scheduler.Review(state, ReviewGrade.Again, at2359Local, VietnamZone);

        Assert.Equal(CardState.Learning, result.State);
        Assert.Equal(1, result.IntervalDays);
        Assert.Equal(0, result.Reps);
        Assert.Equal(lapses + 1, result.Lapses);
        Assert.True(result.Requeue);
        Assert.Equal(at2359Local, result.DueAtUtc);
        Assert.True(result.DueAtUtc < nextLearningDayStartUtc);
    }

    [Theory]
    [InlineData(ReviewGrade.Hard, 1)]
    [InlineData(ReviewGrade.Good, 1)]
    [InlineData(ReviewGrade.Easy, 4)]
    public void Ac10_PassingGrades_StillSetDueAtUtcToFutureLocalMidnight(ReviewGrade grade, int expectedDays)
    {
        var state = new Sm2State(CardState.New, Card.InitialEase, 0, 0, 0);
        var today = LearningDay.From(SampleNowUtc, VietnamZone);
        var expectedDueAtUtc = new LearningDay(today.Date.AddDays(expectedDays)).StartUtc(VietnamZone);

        var result = Sm2Scheduler.Review(state, grade, SampleNowUtc, VietnamZone);

        Assert.Equal(expectedDueAtUtc, result.DueAtUtc);
    }
}

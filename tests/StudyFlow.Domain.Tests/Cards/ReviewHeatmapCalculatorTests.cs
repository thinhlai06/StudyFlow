using StudyFlow.Domain.Modules.Cards;

namespace StudyFlow.Domain.Tests.Cards;

/// <summary>US-41 AC 3, 4, 5: ReviewHeatmapCalculator theo mui gio, bien nua dem, chuoi ngay, nam nhuan va phan muc mau.</summary>
public sealed class ReviewHeatmapCalculatorTests
{
    private static readonly TimeZoneInfo VietnamZone = TimeZoneInfo.FindSystemTimeZoneById("Asia/Ho_Chi_Minh");

    [Fact]
    public void EmptyHistory_ReturnsZeroMetricsAndCurrentYearBounds()
    {
        var nowUtc = new DateTime(2026, 12, 21, 10, 0, 0, DateTimeKind.Utc); // 2026-12-21 17:00 VN

        var result = ReviewHeatmapCalculator.Calculate([], nowUtc, VietnamZone);

        Assert.Equal(2026, result.Year);
        Assert.Equal(2026, result.MinYear);
        Assert.Equal(2026, result.MaxYear);
        Assert.Equal(new DateOnly(2026, 12, 21), result.Today);
        Assert.Equal(0, result.TodayReviewed);
        Assert.Equal(0, result.DailyAverage);
        Assert.Equal(0, result.DaysLearnedPercent);
        Assert.Equal(0, result.LongestStreak);
        Assert.Equal(0, result.CurrentStreak);
        Assert.Empty(result.Days);
    }

    [Fact]
    public void MidnightBoundary_AsiaHoChiMinh_Buckets2359And0000IntoAdjacentLearningDays()
    {
        // 2026-12-21 10:00 VN = 2026-12-21T03:00:00Z
        var nowUtc = new DateTime(2026, 12, 21, 3, 0, 0, DateTimeKind.Utc);
        var logs = new[]
        {
            new DateTime(2026, 12, 20, 16, 59, 59, DateTimeKind.Utc), // 23:59:59 VN ngay 20/12
            new DateTime(2026, 12, 20, 17, 0, 0, DateTimeKind.Utc),   // 00:00:00 VN ngay 21/12
            new DateTime(2026, 12, 21, 1, 0, 0, DateTimeKind.Utc),    // 08:00:00 VN ngay 21/12
        };

        var result = ReviewHeatmapCalculator.Calculate(logs, nowUtc, VietnamZone);

        Assert.Equal(2, result.TodayReviewed);
        Assert.Equal(2, result.CurrentStreak);
        Assert.Equal(2, result.LongestStreak);
        Assert.Equal(2, result.Days.Count);
        Assert.Equal(new DateOnly(2026, 12, 20), result.Days[0].Date);
        Assert.Equal(1, result.Days[0].Count);
        Assert.Equal(new DateOnly(2026, 12, 21), result.Days[1].Date);
        Assert.Equal(2, result.Days[1].Count);
        // 3 luot / 2 ngay hoc = 1.5 -> lam tron AwayFromZero = 2
        Assert.Equal(2, result.DailyAverage);
    }

    [Fact]
    public void CurrentStreak_Ac4GracePeriodWhenTodayHasZeroReviews_AndResetsWhenYesterdayMissed()
    {
        var nowUtc = new DateTime(2026, 12, 21, 5, 0, 0, DateTimeKind.Utc); // 2026-12-21 12:00 VN
        var graceLogs = new[]
        {
            new DateTime(2026, 12, 19, 5, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 12, 20, 5, 0, 0, DateTimeKind.Utc),
        };

        var graceResult = ReviewHeatmapCalculator.Calculate(graceLogs, nowUtc, VietnamZone);
        Assert.Equal(0, graceResult.TodayReviewed);
        Assert.Equal(2, graceResult.CurrentStreak);
        Assert.Equal(2, graceResult.LongestStreak);

        var brokenLogs = new[]
        {
            new DateTime(2026, 12, 18, 5, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 12, 19, 5, 0, 0, DateTimeKind.Utc),
        };
        var brokenResult = ReviewHeatmapCalculator.Calculate(brokenLogs, nowUtc, VietnamZone);
        Assert.Equal(0, brokenResult.CurrentStreak);
        Assert.Equal(2, brokenResult.LongestStreak);
    }

    [Fact]
    public void LongestStreak_SpansNewYearBoundary_WhileYearMetricsFilterToRequestedYear()
    {
        var nowUtc = new DateTime(2026, 1, 10, 5, 0, 0, DateTimeKind.Utc);
        var logs = new[]
        {
            // 2 ngay cuoi 2025 (10 luot/ngay)
            new DateTime(2025, 12, 30, 5, 0, 0, DateTimeKind.Utc),
            new DateTime(2025, 12, 30, 6, 0, 0, DateTimeKind.Utc),
            new DateTime(2025, 12, 31, 5, 0, 0, DateTimeKind.Utc),
            new DateTime(2025, 12, 31, 6, 0, 0, DateTimeKind.Utc),
            // 2 ngay dau 2026 (1 luot/ngay) -> tong chuoi 4 ngay vat qua giao thua
            new DateTime(2026, 1, 1, 5, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 1, 2, 5, 0, 0, DateTimeKind.Utc),
        };

        var view2025 = ReviewHeatmapCalculator.Calculate(logs, nowUtc, VietnamZone, requestedYear: 2025);
        Assert.Equal(2025, view2025.Year);
        Assert.Equal(2025, view2025.MinYear);
        Assert.Equal(2026, view2025.MaxYear);
        Assert.Equal(4, view2025.LongestStreak);
        Assert.Equal(0, view2025.CurrentStreak);
        Assert.Equal(2, view2025.Days.Count);
        Assert.Equal(2, view2025.DailyAverage);

        var view2026 = ReviewHeatmapCalculator.Calculate(logs, nowUtc, VietnamZone, requestedYear: 2026);
        Assert.Equal(4, view2026.LongestStreak);
        Assert.Equal(2, view2026.Days.Count);
        Assert.Equal(1, view2026.DailyAverage);
        // 2 ngay / 10 ngay da troi qua cua 2026 = 20%
        Assert.Equal(20, view2026.DaysLearnedPercent);
    }

    [Fact]
    public void DaysLearnedPercent_Uses366ForLeapYear2024_And365For2025()
    {
        var nowUtc = new DateTime(2026, 6, 1, 5, 0, 0, DateTimeKind.Utc);
        // 183 ngay trong nam 2024 (nhuan 366 -> 50.0% = 50%), 183 ngay trong nam 2025 (365 -> 50.13% = 50%),
        // kiem tra 73 ngay: 73/366 = 19.94% -> 20%, 366/366 = 100%, 182/366 = 49.72% -> 50%.
        // Dung 183 ngay vs 366: chon 147 ngay: 147/366 = 40.16% -> 40%; 147/365 = 40.27% -> 40%.
        // Chon 111 ngay: 111/366 = 30.32% -> 30%; 112/365 = 30.68% -> 31% vs 112/366 = 30.60% -> 31%.
        // Chon 183/366 = 50%, 182/365 = 49.86% -> 50%. Chon 55 ngay: 55/366 = 15.02% -> 15%; 55/365 = 15.06% -> 15%.
        // Chon 90 ngay: 90/366 = 24.59% -> 25%; 181 ngay: 181/366 = 49.45% -> 49%, con 181/365 = 49.589% -> 50%!
        var logs2024 = Enumerable.Range(0, 181)
            .Select(i => new DateTime(2024, 1, 1, 5, 0, 0, DateTimeKind.Utc).AddDays(i));
        var logs2025 = Enumerable.Range(0, 181)
            .Select(i => new DateTime(2025, 1, 1, 5, 0, 0, DateTimeKind.Utc).AddDays(i));
        var allLogs = logs2024.Concat(logs2025).ToList();

        var res2024 = ReviewHeatmapCalculator.Calculate(allLogs, nowUtc, VietnamZone, requestedYear: 2024);
        var res2025 = ReviewHeatmapCalculator.Calculate(allLogs, nowUtc, VietnamZone, requestedYear: 2025);

        Assert.Equal(49, res2024.DaysLearnedPercent);
        Assert.Equal(50, res2025.DaysLearnedPercent);
    }

    [Fact]
    public void LevelCalculation_DistributesOneToFourAcrossCounts()
    {
        var nowUtc = new DateTime(2026, 12, 21, 5, 0, 0, DateTimeKind.Utc);
        var logs = new List<DateTime>();
        void AddDay(int day, int count)
        {
            for (var i = 0; i < count; i++)
            {
                logs.Add(new DateTime(2026, 12, day, 5, 0, 0, DateTimeKind.Utc).AddSeconds(i));
            }
        }

        AddDay(1, 1);   // 1/40 -> level 1
        AddDay(2, 12);  // 12/40 -> level 2
        AddDay(3, 25);  // 25/40 -> level 3
        AddDay(4, 40);  // 40/40 -> level 4

        var result = ReviewHeatmapCalculator.Calculate(logs, nowUtc, VietnamZone, requestedYear: 2026);

        Assert.Equal([1, 2, 3, 4], result.Days.Select(d => d.Level));
    }

    [Theory]
    [InlineData(1999)]
    [InlineData(2027)]
    public void RequestedYearOutOfRange_ThrowsArgumentOutOfRange(int invalidYear)
    {
        var nowUtc = new DateTime(2026, 12, 21, 5, 0, 0, DateTimeKind.Utc);
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            ReviewHeatmapCalculator.Calculate([], nowUtc, VietnamZone, invalidYear));
    }

    [Fact]
    public void NonUtcTimestamp_ThrowsArgumentException()
    {
        var nowUtc = new DateTime(2026, 12, 21, 5, 0, 0, DateTimeKind.Utc);
        var localStamp = new DateTime(2026, 12, 21, 5, 0, 0, DateTimeKind.Local);

        Assert.Throws<ArgumentException>(() =>
            ReviewHeatmapCalculator.Calculate([localStamp], nowUtc, VietnamZone));
        Assert.Throws<ArgumentException>(() =>
            ReviewHeatmapCalculator.Calculate([], localStamp, VietnamZone));
    }
}

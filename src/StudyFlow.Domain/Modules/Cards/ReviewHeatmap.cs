using StudyFlow.Domain.SharedKernel;

namespace StudyFlow.Domain.Modules.Cards;

/// <summary>Mot ngay co it nhat mot luot on the trong nam dang xem (US-41).</summary>
public readonly record struct ReviewHeatmapDay(DateOnly Date, int Count, int Level);

/// <summary>Ket qua ban do nhiet on the theo nam va chuoi on the toan lich su (US-41).</summary>
public sealed record ReviewHeatmapResult(
    int Year,
    int MinYear,
    int MaxYear,
    DateOnly Today,
    int TodayReviewed,
    int DailyAverage,
    int DaysLearnedPercent,
    int LongestStreak,
    int CurrentStreak,
    IReadOnlyList<ReviewHeatmapDay> Days);

/// <summary>
/// Ham thuan tong hop lich su ReviewLogs (UTC) thanh ban do nhiet on the kieu Anki theo mui gio chu so huu (R2, R3).
/// </summary>
public static class ReviewHeatmapCalculator
{
    public const int EarliestSupportedYear = 2000;

    public static ReviewHeatmapResult Calculate(
        IEnumerable<DateTime> reviewedAtUtc,
        DateTime nowUtc,
        TimeZoneInfo timeZone,
        int? requestedYear = null)
    {
        ArgumentNullException.ThrowIfNull(reviewedAtUtc);
        ArgumentNullException.ThrowIfNull(timeZone);

        if (nowUtc.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException("Thoi diem hien tai phai la UTC (DateTimeKind.Utc).", nameof(nowUtc));
        }

        var today = LearningDay.From(nowUtc, timeZone).Date;
        var maxYear = today.Year;
        var year = requestedYear ?? maxYear;

        if (year < EarliestSupportedYear || year > maxYear)
        {
            throw new ArgumentOutOfRangeException(
                nameof(requestedYear),
                year,
                $"Nam phai nam trong khoang tu {EarliestSupportedYear} den {maxYear}.");
        }

        var countsByDay = new Dictionary<DateOnly, int>();
        var minYear = maxYear;

        foreach (var utc in reviewedAtUtc)
        {
            if (utc.Kind != DateTimeKind.Utc)
            {
                throw new ArgumentException("Moi moc ReviewLog phai la UTC (DateTimeKind.Utc).", nameof(reviewedAtUtc));
            }

            var day = LearningDay.From(utc, timeZone).Date;
            countsByDay[day] = countsByDay.TryGetValue(day, out var existing) ? existing + 1 : 1;

            if (day.Year >= EarliestSupportedYear && day.Year < minYear)
            {
                minYear = day.Year;
            }
        }

        var todayReviewed = countsByDay.GetValueOrDefault(today, 0);
        var currentStreak = ComputeCurrentStreak(countsByDay, today);
        var longestStreak = ComputeLongestStreak(countsByDay.Keys);

        var yearEntries = countsByDay
            .Where(kv => kv.Key.Year == year)
            .OrderBy(kv => kv.Key)
            .ToList();

        var maxCount = yearEntries.Count == 0 ? 0 : yearEntries.Max(kv => kv.Value);
        var totalInYear = yearEntries.Sum(kv => kv.Value);
        var activeDaysInYear = yearEntries.Count;

        var dailyAverage = activeDaysInYear == 0
            ? 0
            : (int)Math.Round(totalInYear / (double)activeDaysInYear, MidpointRounding.AwayFromZero);

        var elapsedDays = year == today.Year
            ? today.DayOfYear
            : (DateTime.IsLeapYear(year) ? 366 : 365);

        var daysLearnedPercent = activeDaysInYear == 0 || elapsedDays <= 0
            ? 0
            : Math.Clamp(
                (int)Math.Round(activeDaysInYear * 100.0 / elapsedDays, MidpointRounding.AwayFromZero),
                0,
                100);

        var days = yearEntries
            .Select(kv => new ReviewHeatmapDay(kv.Key, kv.Value, ComputeLevel(kv.Value, maxCount)))
            .ToList();

        return new ReviewHeatmapResult(
            year,
            minYear,
            maxYear,
            today,
            todayReviewed,
            dailyAverage,
            daysLearnedPercent,
            longestStreak,
            currentStreak,
            days);
    }

    private static int ComputeLevel(int count, int maxCount)
    {
        if (count <= 0 || maxCount <= 0)
        {
            return 0;
        }

        if (maxCount <= 4)
        {
            return Math.Clamp(count, 1, 4);
        }

        return Math.Clamp((int)Math.Ceiling(count * 4.0 / maxCount), 1, 4);
    }

    private static int ComputeCurrentStreak(Dictionary<DateOnly, int> countsByDay, DateOnly today)
    {
        var cursor = countsByDay.ContainsKey(today)
            ? today
            : (countsByDay.ContainsKey(today.AddDays(-1)) ? today.AddDays(-1) : (DateOnly?)null);

        if (cursor is null)
        {
            return 0;
        }

        var streak = 0;
        var day = cursor.Value;
        while (countsByDay.ContainsKey(day))
        {
            streak++;
            day = day.AddDays(-1);
        }

        return streak;
    }

    private static int ComputeLongestStreak(IEnumerable<DateOnly> activeDays)
    {
        var sorted = activeDays.OrderBy(d => d).ToList();
        if (sorted.Count == 0)
        {
            return 0;
        }

        var longest = 1;
        var current = 1;
        for (var i = 1; i < sorted.Count; i++)
        {
            if (sorted[i] == sorted[i - 1].AddDays(1))
            {
                current++;
                if (current > longest)
                {
                    longest = current;
                }
            }
            else
            {
                current = 1;
            }
        }

        return longest;
    }
}

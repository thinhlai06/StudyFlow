namespace StudyFlow.Domain.Modules.Focus;

/// <summary>Pure streak calculation over local learning days (R5).</summary>
public static class StreakCalculator
{
    public static StreakResult Calculate(IEnumerable<DateOnly> reachedDays, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(reachedDays);

        var dayNumbers = new HashSet<int>();
        foreach (var day in reachedDays)
        {
            if (day <= today)
            {
                dayNumbers.Add(day.DayNumber);
            }
        }

        if (dayNumbers.Count == 0)
        {
            return new StreakResult(0, 0, false);
        }

        var todayNumber = today.DayNumber;
        var todayReached = dayNumbers.Contains(todayNumber);

        var current = 0;
        var anchor = todayReached ? todayNumber : todayNumber - 1;
        while (dayNumbers.Contains(anchor))
        {
            current++;
            anchor--;
        }

        var sorted = dayNumbers.ToArray();
        Array.Sort(sorted);

        var longest = 0;
        var run = 0;
        var previous = int.MinValue;
        foreach (var dayNumber in sorted)
        {
            run = dayNumber == previous + 1 ? run + 1 : 1;
            if (run > longest)
            {
                longest = run;
            }

            previous = dayNumber;
        }

        return new StreakResult(current, longest, todayReached);
    }

    public static StreakResult Calculate(IReadOnlyDictionary<DateOnly, int> minutesByDay, DateOnly today, int thresholdMin)
    {
        ArgumentNullException.ThrowIfNull(minutesByDay);
        ArgumentOutOfRangeException.ThrowIfLessThan(thresholdMin, 1);

        var reached = minutesByDay
            .Where(entry => entry.Key <= today && entry.Value >= thresholdMin)
            .Select(entry => entry.Key);

        return Calculate(reached, today);
    }

    public static IReadOnlyList<StreakDayStatus> GetRecentDays(
        IReadOnlyDictionary<DateOnly, int> minutesByDay, DateOnly today, int thresholdMin, int days = 7)
    {
        ArgumentNullException.ThrowIfNull(minutesByDay);
        ArgumentOutOfRangeException.ThrowIfLessThan(thresholdMin, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(days, 1);

        var startDayNumber = Math.Max(0, today.DayNumber - (days - 1));
        var count = today.DayNumber - startDayNumber + 1;
        var result = new StreakDayStatus[count];
        for (var i = 0; i < count; i++)
        {
            var date = DateOnly.FromDayNumber(startDayNumber + i);
            var reached = minutesByDay.TryGetValue(date, out var minutes) && minutes >= thresholdMin;
            result[i] = new StreakDayStatus(date, reached);
        }

        return result;
    }
}

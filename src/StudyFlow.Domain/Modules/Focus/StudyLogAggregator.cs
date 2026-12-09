using StudyFlow.Domain.SharedKernel;

namespace StudyFlow.Domain.Modules.Focus;

public readonly record struct StudyLogSample(DateTime EndedAtUtc, short Minutes, Guid? SubjectId);

public static class StudyLogAggregator
{
    public static IReadOnlyDictionary<DateOnly, int> SumByLearningDay(
        IEnumerable<StudyLogSample> sessions, TimeZoneInfo zone) =>
        sessions.GroupBy(session => LearningDay.From(session.EndedAtUtc, zone).Date)
            .ToDictionary(group => group.Key, group => group.Sum(session => (int)session.Minutes));

    public static IReadOnlyDictionary<DateOnly, int> SumByWeek(IReadOnlyDictionary<DateOnly, int> dailyMinutes) =>
        dailyMinutes.GroupBy(day => day.Key.AddDays(-(((int)day.Key.DayOfWeek + 6) % 7)))
            .ToDictionary(group => group.Key, group => group.Sum(day => day.Value));

    public static IReadOnlyDictionary<string, int> SumBySubject(IEnumerable<StudyLogSample> sessions) =>
        sessions.GroupBy(session => session.SubjectId?.ToString("D") ?? string.Empty)
            .ToDictionary(group => group.Key, group => group.Sum(session => (int)session.Minutes), StringComparer.Ordinal);
}

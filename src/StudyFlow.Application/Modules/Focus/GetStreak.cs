using StudyFlow.Application.Modules.Focus.Ports;
using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Domain.Modules.Focus;
using StudyFlow.Domain.SharedKernel;

namespace StudyFlow.Application.Modules.Focus;

public sealed class GetStreak(IStudyLogService studyLogs, IOwnerSettings settings, IClock clock)
{
    private static readonly DateOnly MinHistoryDate = new(2000, 1, 1);

    public async Task<StreakOverview> ExecuteAsync(CancellationToken cancellationToken)
    {
        var owner = await settings.GetAsync(cancellationToken);
        var today = LearningDay.From(clock.UtcNow, owner.TimeZone).Date;
        var from = today < MinHistoryDate ? today : MinHistoryDate;

        var minutesByDay = await studyLogs.GetMinutesByDayAsync(from, today, cancellationToken);
        var result = StreakCalculator.Calculate(minutesByDay, today, owner.StreakThresholdMin);
        var minutesToday = minutesByDay.GetValueOrDefault(today, 0);
        var minutesLeft = Math.Max(0, owner.StreakThresholdMin - minutesToday);
        var last7Days = StreakCalculator.GetRecentDays(minutesByDay, today, owner.StreakThresholdMin);

        var streak = new StreakDto(
            result.Current,
            result.Longest,
            minutesToday,
            owner.StreakThresholdMin,
            minutesLeft,
            result.TodayReached);

        return new StreakOverview(streak, owner.DailyGoalMin, last7Days);
    }
}

using StudyFlow.Domain.Modules.Focus;

namespace StudyFlow.Application.Modules.Focus;

public sealed record StreakDto(
    int Current,
    int Longest,
    int MinutesToday,
    int ThresholdMin,
    int MinutesLeft,
    bool TodayReached);

public sealed record StreakOverview(
    StreakDto Streak,
    int DailyGoalMin,
    IReadOnlyList<StreakDayStatus> Last7Days);

namespace StudyFlow.Domain.Modules.Focus;

public readonly record struct StreakResult(int Current, int Longest, bool TodayReached);

public readonly record struct StreakDayStatus(DateOnly Date, bool Reached);

namespace StudyFlow.Domain.Modules.Cards;

/// <summary>Trang thai lap lich SM-2 dau vao cua mot the (R6).</summary>
public readonly record struct Sm2State(
    CardState State,
    decimal Ease,
    int IntervalDays,
    int Reps,
    int Lapses);

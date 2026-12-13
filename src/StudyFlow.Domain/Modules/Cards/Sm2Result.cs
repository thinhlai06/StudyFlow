namespace StudyFlow.Domain.Modules.Cards;

/// <summary>Ket qua lap lich SM-2 sau mot lan cham the (R6).</summary>
public readonly record struct Sm2Result(
    CardState State,
    decimal Ease,
    int IntervalDays,
    int Reps,
    int Lapses,
    DateTime DueAtUtc,
    bool Requeue);

/// <summary>Khoang hen xem truoc (so ngay) cho ca bon muc cham.</summary>
public readonly record struct Sm2IntervalPreview(
    int AgainDays,
    int HardDays,
    int GoodDays,
    int EasyDays);

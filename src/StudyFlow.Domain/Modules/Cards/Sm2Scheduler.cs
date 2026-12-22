using StudyFlow.Domain.SharedKernel;

namespace StudyFlow.Domain.Modules.Cards;

/// <summary>Bo lap lich SM-2 thuan tinh khoang hen va ngay den han theo R2, R3, R6.</summary>
public static class Sm2Scheduler
{
    public const decimal MinEase = 1.30m;
    public const int MinIntervalDays = 1;
    public const int MaxIntervalDays = 36_500;

    private const decimal AgainEaseDelta = -0.20m;
    private const decimal HardEaseDelta = -0.15m;
    private const decimal EasyEaseDelta = 0.15m;
    private const decimal HardMultiplier = 1.2m;
    private const decimal EasyMultiplier = 1.3m;

    /// <summary>Xem truoc khoang hen (so ngay) cho ca bon muc Again, Hard, Good, Easy.</summary>
    public static Sm2IntervalPreview PreviewIntervals(Sm2State state)
    {
        ValidateState(state);

        const int again = 1;

        if (state.Reps == 0)
        {
            return new Sm2IntervalPreview(again, 1, 1, 4);
        }

        var good = state.Reps == 1
            ? 6
            : ClampInterval(state.IntervalDays * state.Ease);

        var hardRaw = ClampInterval(state.IntervalDays * HardMultiplier);
        var hard = Math.Min(hardRaw, good);

        var easyRaw = ClampInterval(state.IntervalDays * state.Ease * EasyMultiplier);
        var easy = Math.Min(MaxIntervalDays, Math.Max(easyRaw, good + 1));

        return new Sm2IntervalPreview(again, hard, good, easy);
    }

    /// <summary>
    /// Tinh trang thai SM-2 moi va moc den han UTC cho mot lan cham:
    /// Again giu DueAtUtc = nowUtc (trong ngay hoc hien tai); Hard/Good/Easy dung 00:00 dia phuong cua ngay den han.
    /// </summary>
    public static Sm2Result Review(Sm2State state, ReviewGrade grade, DateTime nowUtc, TimeZoneInfo timeZone)
    {
        ValidateState(state);

        if (!Enum.IsDefined(grade))
        {
            throw new ArgumentOutOfRangeException(nameof(grade), grade, "Muc cham khong hop le.");
        }

        if (nowUtc.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException("Thoi diem phai la UTC (DateTimeKind.Utc).", nameof(nowUtc));
        }

        ArgumentNullException.ThrowIfNull(timeZone);

        var preview = PreviewIntervals(state);

        var (intervalDays, easeDelta, newState, newReps, newLapses, requeue) = grade switch
        {
            ReviewGrade.Again => (preview.AgainDays, AgainEaseDelta, CardState.Learning, 0, state.Lapses + 1, true),
            ReviewGrade.Hard => (preview.HardDays, HardEaseDelta, CardState.Review, state.Reps + 1, state.Lapses, false),
            ReviewGrade.Good => (preview.GoodDays, 0m, CardState.Review, state.Reps + 1, state.Lapses, false),
            ReviewGrade.Easy => (preview.EasyDays, EasyEaseDelta, CardState.Review, state.Reps + 1, state.Lapses, false),
            _ => throw new ArgumentOutOfRangeException(nameof(grade), grade, "Muc cham khong hop le."),
        };

        var newEase = Math.Max(MinEase, state.Ease + easeDelta);
        var dueAtUtc = grade == ReviewGrade.Again
            ? nowUtc
            : new LearningDay(LearningDay.From(nowUtc, timeZone).Date.AddDays(intervalDays)).StartUtc(timeZone);

        return new Sm2Result(newState, newEase, intervalDays, newReps, newLapses, dueAtUtc, requeue);
    }

    private static void ValidateState(Sm2State state)
    {
        if (!Enum.IsDefined(state.State))
        {
            throw new ArgumentOutOfRangeException(nameof(state), state.State, "Trang thai the khong hop le.");
        }

        if (state.Ease < MinEase)
        {
            throw new ArgumentOutOfRangeException(nameof(state), state.Ease, $"He so de phai tu {MinEase} tro len.");
        }

        if (state.IntervalDays < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(state), state.IntervalDays, "Khoang hen khong duoc am.");
        }

        if (state.Reps < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(state), state.Reps, "So lan on lien tiep khong duoc am.");
        }

        if (state.Lapses < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(state), state.Lapses, "So lan quen khong duoc am.");
        }
    }

    private static int ClampInterval(decimal raw)
    {
        var clamped = Math.Clamp(raw, MinIntervalDays, MaxIntervalDays);
        return (int)Math.Round(clamped, MidpointRounding.AwayFromZero);
    }
}

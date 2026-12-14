namespace StudyFlow.Domain.Modules.Cards;

/// <summary>Thong tin toi thieu cua mot luot cham trong ngay hoc de dem han muc (R7).</summary>
public readonly record struct Sm2DailyReviewEntry(Guid CardId, int IntervalBefore);

/// <summary>So the da hoc va con lai trong ngay hoc hien tai cua mot bo the (R7).</summary>
public readonly record struct Sm2DailyLimitUsage(
    int NewCardsStudied,
    int ReviewCardsStudied,
    int RemainingNewCards,
    int RemainingReviewCards);

/// <summary>Ham thuan dem han muc the moi va the on moi ngay theo R7.</summary>
public static class Sm2DailyLimit
{
    /// <summary>
    /// Tinh so the moi va the on da hoc trong ngay hoc hien tai va so luot con lai.
    /// Mot the co it nhat mot dong IntervalBefore = 0 duoc tinh 1 lan la the moi; cac the khac nhau con lai la the on.
    /// </summary>
    public static Sm2DailyLimitUsage Calculate(
        IEnumerable<Sm2DailyReviewEntry> todayLogs,
        int newLimit,
        int reviewLimit)
    {
        ArgumentNullException.ThrowIfNull(todayLogs);

        if (newLimit < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(newLimit), newLimit, "Han muc the moi khong duoc am.");
        }

        if (reviewLimit < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(reviewLimit), reviewLimit, "Han muc the on khong duoc am.");
        }

        var allCardIds = new HashSet<Guid>();
        var newCardIds = new HashSet<Guid>();

        foreach (var entry in todayLogs)
        {
            if (entry.CardId == Guid.Empty)
            {
                throw new ArgumentException("CardId khong duoc rong.", nameof(todayLogs));
            }

            if (entry.IntervalBefore < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(todayLogs), entry.IntervalBefore, "IntervalBefore khong duoc am.");
            }

            allCardIds.Add(entry.CardId);
            if (entry.IntervalBefore == 0)
            {
                newCardIds.Add(entry.CardId);
            }
        }

        var newStudied = newCardIds.Count;
        var reviewStudied = allCardIds.Count - newStudied;
        var remainingNew = Math.Max(0, newLimit - newStudied);
        var remainingReview = Math.Max(0, reviewLimit - reviewStudied);

        return new Sm2DailyLimitUsage(newStudied, reviewStudied, remainingNew, remainingReview);
    }

    /// <inheritdoc cref="Calculate(IEnumerable{Sm2DailyReviewEntry}, int, int)"/>
    public static Sm2DailyLimitUsage Calculate(
        IEnumerable<ReviewLog> todayLogs,
        int newLimit,
        int reviewLimit)
    {
        ArgumentNullException.ThrowIfNull(todayLogs);

        return Calculate(Project(todayLogs), newLimit, reviewLimit);
    }

    private static IEnumerable<Sm2DailyReviewEntry> Project(IEnumerable<ReviewLog> todayLogs)
    {
        foreach (var log in todayLogs)
        {
            ArgumentNullException.ThrowIfNull(log);
            yield return new Sm2DailyReviewEntry(log.CardId, log.IntervalBefore);
        }
    }
}

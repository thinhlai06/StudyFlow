namespace StudyFlow.Domain.Modules.Cards;

/// <summary>
/// So lieu hang doi can hoc hom nay cua mot bo the theo phong cach Anki (US-41):
/// Moi (New), Dang hoc (Learn - State Learning den han) va Den han (Due - State Review den han), da ap han muc ngay (R7).
/// </summary>
public readonly record struct DeckTodayCounts(int New, int Learn, int Due)
{
    public static DeckTodayCounts Empty { get; } = new(0, 0, 0);

    public int Total => New + Learn + Due;

    public static DeckTodayCounts Calculate(DeckCounts counts, Sm2DailyLimitUsage usage)
    {
        var todayNew = Math.Min(Math.Max(0, counts.New), Math.Max(0, usage.RemainingNewCards));
        var reviewBudget = Math.Max(0, usage.RemainingReviewCards);
        var learningDue = Math.Clamp(counts.LearningDue, 0, Math.Max(0, counts.Due));
        var reviewDue = Math.Max(0, counts.Due - learningDue);

        var todayLearn = Math.Min(learningDue, reviewBudget);
        var todayDue = Math.Min(reviewDue, Math.Max(0, reviewBudget - todayLearn));

        return new DeckTodayCounts(todayNew, todayLearn, todayDue);
    }
}

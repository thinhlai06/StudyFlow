using StudyFlow.Domain.Modules.Cards;

namespace StudyFlow.Domain.Tests.Cards;

/// <summary>US-41 AC 1, 2: tach LearningDue / ReviewDue trong DeckCounts va tinh hang doi hom nay New / Learn / Due.</summary>
public sealed class DeckTodayCountsTests
{
    private static readonly DateTime NextDayStartUtc = new(2026, 12, 21, 17, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void From_TracksLearningDueSeparatelyFromReviewDue()
    {
        var cards = new List<CardCountSnapshot>
        {
            new(CardState.New, 0, NextDayStartUtc.AddDays(-1)),
            new(CardState.New, 0, NextDayStartUtc.AddDays(-1)),
            new(CardState.Learning, 1, NextDayStartUtc.AddHours(-2)),
            new(CardState.Learning, 1, NextDayStartUtc.AddMinutes(-1)),
            new(CardState.Learning, 1, NextDayStartUtc), // chua den han (ngay mai)
            new(CardState.Review, 6, NextDayStartUtc.AddHours(-1)),
            new(CardState.Review, 30, NextDayStartUtc.AddDays(-3)),
            new(CardState.Review, 30, NextDayStartUtc.AddDays(10)), // chua den han
        };

        var counts = DeckCounts.From(cards, NextDayStartUtc);

        Assert.Equal(2, counts.New);
        Assert.Equal(4, counts.Learning);
        Assert.Equal(2, counts.Mature);
        Assert.Equal(4, counts.Due);
        Assert.Equal(2, counts.LearningDue);
        Assert.Equal(2, counts.ReviewDue);
    }

    [Fact]
    public void Calculate_Ac1Scenario_AppliesDailyLimitsAndPrioritizesLearnBeforeDue()
    {
        // AC 1: 30 New, 3 Learning due, 5 Review due; NewPerDay=20 (da hoc 2 -> con 18), ReviewPerDay=6 (da hoc 1 -> con 5).
        var counts = new DeckCounts(New: 30, Learning: 6, Mature: 4, Due: 8, LearningDue: 3);
        var usage = new Sm2DailyLimitUsage(
            NewCardsStudied: 2,
            ReviewCardsStudied: 1,
            RemainingNewCards: 18,
            RemainingReviewCards: 5);

        var queue = DeckTodayCounts.Calculate(counts, usage);

        Assert.Equal(new DeckTodayCounts(New: 18, Learn: 3, Due: 2), queue);
        Assert.Equal(23, queue.Total);
    }

    [Fact]
    public void Calculate_Ac2Scenario_WhenLimitsExhausted_ReturnsAllZeros()
    {
        var counts = new DeckCounts(New: 25, Learning: 4, Mature: 10, Due: 9, LearningDue: 3);
        var usage = new Sm2DailyLimitUsage(
            NewCardsStudied: 20,
            ReviewCardsStudied: 200,
            RemainingNewCards: 0,
            RemainingReviewCards: 0);

        var queue = DeckTodayCounts.Calculate(counts, usage);

        Assert.Equal(DeckTodayCounts.Empty, queue);
        Assert.Equal(0, queue.Total);
    }

    [Fact]
    public void Calculate_WhenLearningDueExceedsRemainingReview_CapsLearnAndZeroesDue()
    {
        var counts = new DeckCounts(New: 4, Learning: 5, Mature: 10, Due: 15, LearningDue: 5);
        var usage = new Sm2DailyLimitUsage(0, 197, RemainingNewCards: 20, RemainingReviewCards: 3);

        var queue = DeckTodayCounts.Calculate(counts, usage);

        Assert.Equal(new DeckTodayCounts(New: 4, Learn: 3, Due: 0), queue);
    }

    [Fact]
    public void Calculate_TotalAlwaysEqualsCappedDuePlusCappedNew()
    {
        var counts = new DeckCounts(New: 12, Learning: 5, Mature: 8, Due: 7, LearningDue: 4);
        var usage = new Sm2DailyLimitUsage(5, 195, RemainingNewCards: 15, RemainingReviewCards: 5);

        var queue = DeckTodayCounts.Calculate(counts, usage);

        var expectedTotal = Math.Min(counts.New, usage.RemainingNewCards) + Math.Min(counts.Due, usage.RemainingReviewCards);
        Assert.Equal(expectedTotal, queue.Total);
    }
}

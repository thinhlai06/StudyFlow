using StudyFlow.Domain.Modules.Cards;

namespace StudyFlow.Domain.Tests.Cards;

/// <summary>US-24a AC 7: Sm2DailyLimit dem han muc the moi va the on trong ngay hoc (R7).</summary>
public sealed class Sm2DailyLimitTests
{
    private static readonly DateTime SampleReviewedAtUtc = new(2026, 12, 10, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Ac7_EmptyLogs_ReturnsZeroStudiedAndFullLimits()
    {
        var usage = Sm2DailyLimit.Calculate(Array.Empty<Sm2DailyReviewEntry>(), newLimit: 20, reviewLimit: 100);

        Assert.Equal(0, usage.NewCardsStudied);
        Assert.Equal(0, usage.ReviewCardsStudied);
        Assert.Equal(20, usage.RemainingNewCards);
        Assert.Equal(100, usage.RemainingReviewCards);
    }

    [Fact]
    public void Ac7_RepeatedNewCardAndRepeatedReviewCard_EachCountedOnceInSingleGroup()
    {
        var newCardId = Guid.NewGuid();
        var reviewCardId = Guid.NewGuid();

        // The moi bam Again (IntervalBefore = 0) roi bam Good (IntervalBefore = 1);
        // The cu cham 2 lan (IntervalBefore = 6 roi 1).
        var entries = new[]
        {
            new Sm2DailyReviewEntry(newCardId, IntervalBefore: 0),
            new Sm2DailyReviewEntry(newCardId, IntervalBefore: 1),
            new Sm2DailyReviewEntry(reviewCardId, IntervalBefore: 6),
            new Sm2DailyReviewEntry(reviewCardId, IntervalBefore: 1),
        };

        var usage = Sm2DailyLimit.Calculate(entries, newLimit: 20, reviewLimit: 100);

        Assert.Equal(1, usage.NewCardsStudied);
        Assert.Equal(1, usage.ReviewCardsStudied);
        Assert.Equal(19, usage.RemainingNewCards);
        Assert.Equal(99, usage.RemainingReviewCards);
    }

    [Fact]
    public void Ac7_ReversedOrderForSameNewCard_StillCountsOnceAsNewAndZeroAsReview()
    {
        var newCardId = Guid.NewGuid();

        var entries = new[]
        {
            new Sm2DailyReviewEntry(newCardId, IntervalBefore: 1),
            new Sm2DailyReviewEntry(newCardId, IntervalBefore: 0),
        };

        var usage = Sm2DailyLimit.Calculate(entries, newLimit: 10, reviewLimit: 50);

        Assert.Equal(1, usage.NewCardsStudied);
        Assert.Equal(0, usage.ReviewCardsStudied);
        Assert.Equal(9, usage.RemainingNewCards);
        Assert.Equal(50, usage.RemainingReviewCards);
    }

    [Fact]
    public void Ac7_LimitSmallerThanStudied_RemainingClampsToZero()
    {
        var entries = new[]
        {
            new Sm2DailyReviewEntry(Guid.NewGuid(), IntervalBefore: 0),
            new Sm2DailyReviewEntry(Guid.NewGuid(), IntervalBefore: 0),
            new Sm2DailyReviewEntry(Guid.NewGuid(), IntervalBefore: 0),
            new Sm2DailyReviewEntry(Guid.NewGuid(), IntervalBefore: 5),
            new Sm2DailyReviewEntry(Guid.NewGuid(), IntervalBefore: 12),
        };

        var usage = Sm2DailyLimit.Calculate(entries, newLimit: 1, reviewLimit: 0);

        Assert.Equal(3, usage.NewCardsStudied);
        Assert.Equal(2, usage.ReviewCardsStudied);
        Assert.Equal(0, usage.RemainingNewCards);
        Assert.Equal(0, usage.RemainingReviewCards);
    }

    [Fact]
    public void Ac7_ReviewLogOverload_ProducesSameUsageAsEntryOverload()
    {
        var newCardId = Guid.NewGuid();
        var reviewCardId = Guid.NewGuid();

        var logs = new[]
        {
            new ReviewLog(newCardId, ReviewGrade.Again, SampleReviewedAtUtc, intervalBefore: 0, intervalAfter: 1),
            new ReviewLog(newCardId, ReviewGrade.Good, SampleReviewedAtUtc.AddMinutes(5), intervalBefore: 1, intervalAfter: 1),
            new ReviewLog(reviewCardId, ReviewGrade.Hard, SampleReviewedAtUtc.AddMinutes(10), intervalBefore: 6, intervalAfter: 7),
            new ReviewLog(reviewCardId, ReviewGrade.Again, SampleReviewedAtUtc.AddMinutes(12), intervalBefore: 7, intervalAfter: 1),
        };

        var usage = Sm2DailyLimit.Calculate(logs, newLimit: 5, reviewLimit: 10);

        Assert.Equal(1, usage.NewCardsStudied);
        Assert.Equal(1, usage.ReviewCardsStudied);
        Assert.Equal(4, usage.RemainingNewCards);
        Assert.Equal(9, usage.RemainingReviewCards);
    }

    [Fact]
    public void Ac7_InvalidInputs_ThrowArgumentException()
    {
        var validEntries = Array.Empty<Sm2DailyReviewEntry>();

        Assert.Throws<ArgumentNullException>(() => Sm2DailyLimit.Calculate((IEnumerable<Sm2DailyReviewEntry>)null!, 20, 100));
        Assert.Throws<ArgumentNullException>(() => Sm2DailyLimit.Calculate((IEnumerable<ReviewLog>)null!, 20, 100));
        Assert.ThrowsAny<ArgumentException>(() => Sm2DailyLimit.Calculate(validEntries, newLimit: -1, reviewLimit: 100));
        Assert.ThrowsAny<ArgumentException>(() => Sm2DailyLimit.Calculate(validEntries, newLimit: 20, reviewLimit: -1));

        var negativeInterval = new[] { new Sm2DailyReviewEntry(Guid.NewGuid(), IntervalBefore: -1) };
        Assert.ThrowsAny<ArgumentException>(() => Sm2DailyLimit.Calculate(negativeInterval, 20, 100));

        var emptyCardId = new[] { new Sm2DailyReviewEntry(Guid.Empty, IntervalBefore: 0) };
        Assert.ThrowsAny<ArgumentException>(() => Sm2DailyLimit.Calculate(emptyCardId, 20, 100));
    }
}

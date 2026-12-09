using StudyFlow.Domain.Modules.Cards;
using StudyFlow.Domain.SharedKernel;

namespace StudyFlow.Domain.Tests.Cards;

/// <summary>US-21 AC 6, 7: dem Moi / Dang hoc / Thuoc / Den han theo nguong 21 ngay va bien ngay hoc.</summary>
public sealed class DeckCountsTests
{
    private static readonly DateTime NextDayStartUtc = new(2026, 12, 9, 17, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void MatureIntervalDays_Is21() =>
        Assert.Equal(21, CardRules.MatureIntervalDays);

    [Fact]
    public void From_EmptyCards_ReturnsZeros()
    {
        var counts = DeckCounts.From([], NextDayStartUtc);

        Assert.Equal(DeckCounts.Empty, counts);
        Assert.Equal(0, counts.Total);
    }

    [Fact]
    public void From_Ac6Scenario_CountsNewLearningMatureAndDue()
    {
        var cards = new List<CardCountSnapshot>();

        // 10 the Moi (ke ca co DueAt qua khu van khong tinh vao den han).
        for (var i = 0; i < 10; i++)
        {
            cards.Add(new CardCountSnapshot(CardState.New, 0, NextDayStartUtc.AddDays(-1)));
        }

        // 5 the khoang hen 6 ngay (2 da den han, 3 chua den han).
        cards.Add(new CardCountSnapshot(CardState.Learning, 6, NextDayStartUtc.AddHours(-2)));
        cards.Add(new CardCountSnapshot(CardState.Review, 6, NextDayStartUtc.AddMinutes(-1)));
        cards.Add(new CardCountSnapshot(CardState.Review, 6, NextDayStartUtc));
        cards.Add(new CardCountSnapshot(CardState.Review, 6, NextDayStartUtc.AddDays(2)));
        cards.Add(new CardCountSnapshot(CardState.Review, 6, NextDayStartUtc.AddDays(5)));

        // 3 the khoang hen 30 ngay (1 da den han, 2 chua den han).
        cards.Add(new CardCountSnapshot(CardState.Review, 30, NextDayStartUtc.AddDays(-3)));
        cards.Add(new CardCountSnapshot(CardState.Review, 30, NextDayStartUtc.AddDays(10)));
        cards.Add(new CardCountSnapshot(CardState.Review, 30, NextDayStartUtc.AddDays(25)));

        var counts = DeckCounts.From(cards, NextDayStartUtc);

        Assert.Equal(10, counts.New);
        Assert.Equal(5, counts.Learning);
        Assert.Equal(3, counts.Mature);
        Assert.Equal(3, counts.Due);
        Assert.Equal(18, counts.Total);
    }

    [Fact]
    public void From_IntervalBoundary20And21_SplitsLearningAndMature()
    {
        var cards = new[]
        {
            new CardCountSnapshot(CardState.Review, 20, NextDayStartUtc.AddDays(5)),
            new CardCountSnapshot(CardState.Review, 21, NextDayStartUtc.AddDays(5)),
        };

        var counts = DeckCounts.From(cards, NextDayStartUtc);

        Assert.Equal(0, counts.New);
        Assert.Equal(1, counts.Learning);
        Assert.Equal(1, counts.Mature);
        Assert.Equal(0, counts.Due);
    }

    [Fact]
    public void From_Ac7HoChiMinhTimezoneBoundary_2359Vs0000()
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById("Asia/Ho_Chi_Minh");
        // 2026-12-09 17:00 gio VN = 2026-12-09T10:00:00Z.
        var nowUtc = new DateTime(2026, 12, 9, 10, 0, 0, DateTimeKind.Utc);
        var today = LearningDay.From(nowUtc, zone);
        var nextStartUtc = new LearningDay(today.Date.AddDays(1)).StartUtc(zone);

        // 23:30 va 23:59:59 gio VN ngay 09/12 la 16:30Z va 16:59:59Z -> den han.
        // 00:00:00 va 00:30:00 gio VN ngay 10/12 la 17:00:00Z va 17:30:00Z -> KHONG den han.
        var cards = new[]
        {
            new CardCountSnapshot(CardState.Review, 5, new DateTime(2026, 12, 9, 16, 30, 0, DateTimeKind.Utc)),
            new CardCountSnapshot(CardState.Review, 5, new DateTime(2026, 12, 9, 16, 59, 59, DateTimeKind.Utc)),
            new CardCountSnapshot(CardState.Review, 5, new DateTime(2026, 12, 9, 17, 0, 0, DateTimeKind.Utc)),
            new CardCountSnapshot(CardState.Review, 5, new DateTime(2026, 12, 9, 17, 30, 0, DateTimeKind.Utc)),
        };

        var counts = DeckCounts.From(cards, nextStartUtc);

        Assert.Equal(4, counts.Learning);
        Assert.Equal(2, counts.Due);
    }

    [Fact]
    public void From_StrictTickBoundary_AndOverdueCards()
    {
        var cards = new[]
        {
            new CardCountSnapshot(CardState.Learning, 1, NextDayStartUtc.AddTicks(-1)),
            new CardCountSnapshot(CardState.Learning, 1, NextDayStartUtc),
            new CardCountSnapshot(CardState.Review, 25, NextDayStartUtc.AddDays(-10)),
            new CardCountSnapshot(CardState.New, 0, NextDayStartUtc.AddDays(-10)),
        };

        var counts = DeckCounts.From(cards, NextDayStartUtc);

        Assert.Equal(1, counts.New);
        Assert.Equal(2, counts.Learning);
        Assert.Equal(1, counts.Mature);
        Assert.Equal(2, counts.Due);
    }

    [Theory]
    [InlineData(DateTimeKind.Local)]
    [InlineData(DateTimeKind.Unspecified)]
    public void From_NonUtcCutoff_Throws(DateTimeKind kind)
    {
        var nonUtc = new DateTime(2026, 12, 9, 17, 0, 0, kind);
        Assert.Throws<ArgumentException>(() => DeckCounts.From([], nonUtc));
    }
}

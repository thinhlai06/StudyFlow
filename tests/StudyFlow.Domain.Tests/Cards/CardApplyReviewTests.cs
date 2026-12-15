using StudyFlow.Domain.Modules.Cards;

namespace StudyFlow.Domain.Tests.Cards;

/// <summary>US-24b AC 5: Card.ToSm2State va Card.ApplyReview cap nhat lich on SM-2, giu nguyen noi dung va bo the.</summary>
public sealed class CardApplyReviewTests
{
    private static readonly DateTime CreatedUtc = new(2026, 12, 10, 9, 0, 0, DateTimeKind.Utc);
    private static readonly TimeZoneInfo VietnamZone = TimeZoneInfo.FindSystemTimeZoneById("Asia/Ho_Chi_Minh");

    [Fact]
    public void ToSm2State_MapsCurrentSchedulingColumns()
    {
        var deckId = Guid.NewGuid();
        var card = Card.CreateNew(deckId, "ubiquitous", "phổ biến", CreatedUtc);

        var state = card.ToSm2State();

        Assert.Equal(CardState.New, state.State);
        Assert.Equal(Card.InitialEase, state.Ease);
        Assert.Equal(0, state.IntervalDays);
        Assert.Equal(0, state.Reps);
        Assert.Equal(0, state.Lapses);
    }

    [Fact]
    public void ApplyReview_UpdatesSchedulingColumnsFromSm2Result_AndPreservesIdentityAndContent()
    {
        var deckId = Guid.NewGuid();
        var card = Card.CreateNew(deckId, "ubiquitous", "phổ biến", CreatedUtc);
        var reviewedAtUtc = new DateTime(2026, 12, 14, 14, 0, 0, DateTimeKind.Utc);

        var easyResult = Sm2Scheduler.Review(card.ToSm2State(), ReviewGrade.Easy, reviewedAtUtc, VietnamZone);
        card.ApplyReview(easyResult);

        Assert.Equal(deckId, card.DeckId);
        Assert.Equal("ubiquitous", card.Front);
        Assert.Equal("phổ biến", card.Back);
        Assert.Equal(CardState.Review, card.State);
        Assert.Equal(2.65m, card.Ease);
        Assert.Equal(4, card.IntervalDays);
        Assert.Equal(1, card.Reps);
        Assert.Equal(0, card.Lapses);
        Assert.Equal(easyResult.DueAtUtc, card.DueAt);

        var againResult = Sm2Scheduler.Review(card.ToSm2State(), ReviewGrade.Again, reviewedAtUtc.AddDays(4), VietnamZone);
        card.ApplyReview(againResult);

        Assert.Equal(CardState.Learning, card.State);
        Assert.Equal(2.45m, card.Ease);
        Assert.Equal(1, card.IntervalDays);
        Assert.Equal(0, card.Reps);
        Assert.Equal(1, card.Lapses);
        Assert.Equal(againResult.DueAtUtc, card.DueAt);
    }
}

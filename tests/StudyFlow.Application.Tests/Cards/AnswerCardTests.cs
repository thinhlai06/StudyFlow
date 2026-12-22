using StudyFlow.Application.Modules.Cards;
using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Domain.Modules.Cards;

namespace StudyFlow.Application.Tests.Cards;

/// <summary>US-24b AC 4, 5, 11: cham the cap nhat Card + ghi 1 ReviewLog nguyen tu, Again tra requeue=true va intervals moi.</summary>
public sealed class AnswerCardTests
{
    private static readonly DateTime NowUtc = new(2026, 12, 14, 9, 0, 0, DateTimeKind.Utc);
    private readonly FakeDeckRepository decks = new();
    private readonly FakeCardRepository cards = new();
    private readonly FakeReviewLogRepository reviewLogs;
    private readonly FakeCardsClock clock = new(NowUtc);
    private readonly FakeCardsOwnerSettings settings = new("Asia/Ho_Chi_Minh");

    public AnswerCardTests()
    {
        reviewLogs = new FakeReviewLogRepository(cards);
    }

    [Fact]
    public async Task InvalidGrade_ThrowsValidationFailed()
    {
        var useCase = new AnswerCard(cards, reviewLogs, clock, settings);

        var ex = await Assert.ThrowsAsync<ValidationFailedException>(() =>
            useCase.HandleAsync(new AnswerCardInput(Guid.NewGuid(), 5), CancellationToken.None));

        Assert.Contains("grade", ex.Errors.Keys);
        Assert.Equal(0, reviewLogs.SaveReviewCount);
    }

    [Fact]
    public async Task MissingCard_ThrowsNotFound()
    {
        var useCase = new AnswerCard(cards, reviewLogs, clock, settings);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            useCase.HandleAsync(new AnswerCardInput(Guid.NewGuid(), 3), CancellationToken.None));
    }

    [Fact]
    public async Task GradeAgainOnNewCard_RequeuesCard_RecordsReviewLogWithIntervalBeforeZero()
    {
        var deck = decks.Seed("IELTS");
        var card = cards.Seed(deck.Id, "ubiquitous", "phổ biến", NowUtc.AddMinutes(-5));
        var useCase = new AnswerCard(cards, reviewLogs, clock, settings);

        var result = await useCase.HandleAsync(new AnswerCardInput(card.Id, (int)ReviewGrade.Again), CancellationToken.None);

        Assert.True(result.Requeue);
        Assert.Equal("Learning", result.Card.State);
        Assert.Equal(2.30m, result.Card.Ease);
        Assert.Equal(1, result.Card.IntervalDays);
        Assert.Equal(0, result.Card.Reps);
        Assert.Equal(1, result.Card.Lapses);
        Assert.Equal(NowUtc, result.Card.DueAt);
        Assert.Equal(1, reviewLogs.SaveReviewCount);

        var log = Assert.Single(reviewLogs.All);
        Assert.Equal(card.Id, log.CardId);
        Assert.Equal(ReviewGrade.Again, log.Grade);
        Assert.Equal(NowUtc, log.ReviewedAt);
        Assert.Equal(0, log.IntervalBefore);
        Assert.Equal(1, log.IntervalAfter);
        Assert.Equal("4 ngày", result.Intervals.Easy);
    }

    [Fact]
    public async Task GradeEasyOnReviewedCard_UpdatesNextIntervalPreviewAndRequeueFalse()
    {
        var deck = decks.Seed("IELTS");
        var card = cards.Seed(deck.Id, "ephemeral", "ngắn ngủi", NowUtc.AddDays(-2));
        card.ApplyReview(new Sm2Result(CardState.Review, 2.50m, 1, 1, 0, NowUtc.AddHours(-1), false));
        var useCase = new AnswerCard(cards, reviewLogs, clock, settings);

        var result = await useCase.HandleAsync(new AnswerCardInput(card.Id, (int)ReviewGrade.Easy), CancellationToken.None);

        Assert.False(result.Requeue);
        Assert.Equal("Review", result.Card.State);
        Assert.Equal(2.65m, result.Card.Ease);
        Assert.Equal(7, result.Card.IntervalDays);
        Assert.Equal(2, result.Card.Reps);
        Assert.Equal("19 ngày", result.Intervals.Good);

        var log = Assert.Single(reviewLogs.All);
        Assert.Equal(1, log.IntervalBefore);
        Assert.Equal(7, log.IntervalAfter);
    }
}

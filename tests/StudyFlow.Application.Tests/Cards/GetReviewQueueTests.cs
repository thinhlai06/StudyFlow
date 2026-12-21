using StudyFlow.Application.Modules.Cards;
using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Domain.Modules.Cards;

namespace StudyFlow.Application.Tests.Cards;

/// <summary>US-24b AC 6, 11: thu tu hang doi (the on truoc the moi), han muc ngay tu ReviewLogs, thieu deckId -> 400, bo khong co -> 404.</summary>
public sealed class GetReviewQueueTests
{
    private static readonly DateTime NowUtc = new(2026, 12, 14, 9, 0, 0, DateTimeKind.Utc);
    private readonly FakeDeckRepository decks = new();
    private readonly FakeCardRepository cards = new();
    private readonly FakeReviewLogRepository reviewLogs;
    private readonly FakeCardsClock clock = new(NowUtc);
    private readonly FakeCardsOwnerSettings settings = new("Asia/Ho_Chi_Minh");

    public GetReviewQueueTests()
    {
        reviewLogs = new FakeReviewLogRepository(cards);
    }

    [Fact]
    public async Task MissingDeckId_ThrowsValidationFailed()
    {
        var useCase = new GetReviewQueueQuery(decks, reviewLogs, clock, settings);

        var ex = await Assert.ThrowsAsync<ValidationFailedException>(() =>
            useCase.HandleAsync(null, CancellationToken.None));

        Assert.Contains("deckId", ex.Errors.Keys);
    }

    [Fact]
    public async Task MissingDeck_ThrowsNotFound()
    {
        var useCase = new GetReviewQueueQuery(decks, reviewLogs, clock, settings);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            useCase.HandleAsync(Guid.NewGuid(), CancellationToken.None));
    }

    [Fact]
    public async Task OrdersDueBeforeNew_RespectsDailyLimits_AndFormatsIntervalPreviews()
    {
        var deck = decks.Seed("IELTS", newPerDay: 2, reviewPerDay: 2);
        var zone = TimeZoneInfo.FindSystemTimeZoneById("Asia/Ho_Chi_Minh");

        var newDoneToday = cards.Seed(deck.Id, "already-new", "b0", NowUtc.AddDays(-1));
        newDoneToday.ApplyReview(Sm2Scheduler.Review(newDoneToday.ToSm2State(), ReviewGrade.Good, NowUtc.AddHours(-1), zone));
        reviewLogs.Seed(newDoneToday.Id, ReviewGrade.Good, NowUtc.AddHours(-1), 0, 1);

        var dueEarlier = cards.Seed(deck.Id, "due-1", "b1", NowUtc.AddDays(-5));
        dueEarlier.ApplyReview(Sm2Scheduler.Review(dueEarlier.ToSm2State(), ReviewGrade.Easy, NowUtc.AddDays(-5), zone));
        dueEarlier.ApplyReview(new Sm2Result(CardState.Review, 2.65m, 4, 1, 0, NowUtc.AddHours(-2), false));

        var dueLater = cards.Seed(deck.Id, "due-2", "b2", NowUtc.AddDays(-4));
        dueLater.ApplyReview(new Sm2Result(CardState.Review, 2.50m, 6, 2, 0, NowUtc.AddHours(-1), false));

        var notDue = cards.Seed(deck.Id, "not-due", "b3", NowUtc.AddDays(-3));
        notDue.ApplyReview(new Sm2Result(CardState.Review, 2.50m, 6, 2, 0, NowUtc.AddDays(3), false));

        var new1 = cards.Seed(deck.Id, "new-1", "nb1", NowUtc.AddMinutes(-2));
        var new2 = cards.Seed(deck.Id, "new-2", "nb2", NowUtc.AddMinutes(-1));

        var useCase = new GetReviewQueueQuery(decks, reviewLogs, clock, settings);
        var queue = await useCase.HandleAsync(deck.Id, CancellationToken.None);

        Assert.False(queue.DoneToday);
        Assert.Equal(1, queue.NewRemaining);
        Assert.Equal(2, queue.ReviewRemaining);
        Assert.Equal(["due-1", "due-2", "new-1"], queue.Cards.Select(c => c.Front));
        Assert.DoesNotContain(queue.Cards, c => c.Front == "not-due");
        Assert.DoesNotContain(queue.Cards, c => c.Front == "new-2");

        var newCardDto = queue.Cards[^1];
        Assert.Equal("1 ngày", newCardDto.Intervals.Again);
        Assert.Equal("1 ngày", newCardDto.Intervals.Hard);
        Assert.Equal("1 ngày", newCardDto.Intervals.Good);
        Assert.Equal("4 ngày", newCardDto.Intervals.Easy);
    }

    [Fact]
    public async Task WhenQueueIsEmpty_ReturnsDoneTodayTrue()
    {
        var deck = decks.Seed("Empty Deck", newPerDay: 20, reviewPerDay: 200);
        var useCase = new GetReviewQueueQuery(decks, reviewLogs, clock, settings);

        var queue = await useCase.HandleAsync(deck.Id, CancellationToken.None);

        Assert.True(queue.DoneToday);
        Assert.Empty(queue.Cards);
        Assert.Equal(20, queue.NewRemaining);
        Assert.Equal(200, queue.ReviewRemaining);
    }

    [Fact]
    public async Task OrdersLearningDueBeforeOlderReviewDue_MatchingTodayQueue()
    {
        var deck = decks.Seed("Priority", newPerDay: 0, reviewPerDay: 1);

        var olderReview = cards.Seed(deck.Id, "older-review", "b1", NowUtc.AddDays(-5));
        olderReview.ApplyReview(new Sm2Result(CardState.Review, 2.50m, 10, 2, 0, NowUtc.AddDays(-3), false));

        var newerLearning = cards.Seed(deck.Id, "newer-learning", "b2", NowUtc.AddDays(-2));
        newerLearning.ApplyReview(new Sm2Result(CardState.Learning, 2.30m, 1, 0, 1, NowUtc.AddHours(-1), true));

        var useCase = new GetReviewQueueQuery(decks, reviewLogs, clock, settings);
        var queue = await useCase.HandleAsync(deck.Id, CancellationToken.None);

        var served = Assert.Single(queue.Cards);
        Assert.Equal("newer-learning", served.Front);
        Assert.Equal("Learning", served.State);
    }
}

using StudyFlow.Application.Modules.Cards;
using StudyFlow.Domain.Modules.Cards;

namespace StudyFlow.Application.Tests.Cards;

/// <summary>US-24b AC 12: tom tat the can on hom nay cho widget DueCards va /the/on.</summary>
public sealed class GetDueCardsSummaryTests
{
    private static readonly DateTime NowUtc = new(2026, 12, 14, 9, 0, 0, DateTimeKind.Utc);
    private readonly FakeDeckRepository decks = new();
    private readonly FakeCardRepository cards = new();
    private readonly FakeReviewLogRepository reviewLogs;
    private readonly FakeCardsClock clock = new(NowUtc);
    private readonly FakeCardsOwnerSettings settings = new("Asia/Ho_Chi_Minh");

    public GetDueCardsSummaryTests()
    {
        reviewLogs = new FakeReviewLogRepository(cards);
    }

    [Fact]
    public async Task NoDecks_ReturnsHasAnyDecksFalse()
    {
        var useCase = new GetDueCardsSummary(decks, reviewLogs, clock, settings);

        var summary = await useCase.HandleAsync(CancellationToken.None);

        Assert.False(summary.HasAnyDecks);
        Assert.Equal(0, summary.TotalCount);
        Assert.Empty(summary.Decks);
    }

    [Fact]
    public async Task RespectsRemainingDailyLimits_AndSortsByHighestTotalFirst()
    {
        var deckSmall = decks.Seed("Hóa", newPerDay: 2, reviewPerDay: 2, counts: new DeckCounts(New: 1, Learning: 0, Mature: 0, Due: 1));
        var deckBig = decks.Seed("Anh", newPerDay: 5, reviewPerDay: 10, counts: new DeckCounts(New: 10, Learning: 2, Mature: 0, Due: 3));
        var deckExhausted = decks.Seed("Sinh", newPerDay: 1, reviewPerDay: 0, counts: new DeckCounts(New: 4, Learning: 0, Mature: 0, Due: 2));

        var doneNew = cards.Seed(deckExhausted.Id, "cell", "tế bào", NowUtc.AddDays(-1));
        reviewLogs.Seed(doneNew.Id, ReviewGrade.Good, NowUtc.AddMinutes(-30), 0, 1);

        var useCase = new GetDueCardsSummary(decks, reviewLogs, clock, settings);
        var summary = await useCase.HandleAsync(CancellationToken.None);

        Assert.True(summary.HasAnyDecks);
        Assert.Equal(10, summary.TotalCount);
        Assert.Equal(2, summary.Decks.Count);

        Assert.Equal(deckBig.Id, summary.Decks[0].DeckId);
        Assert.Equal(3, summary.Decks[0].DueCount);
        Assert.Equal(5, summary.Decks[0].NewCount);

        Assert.Equal(deckSmall.Id, summary.Decks[1].DeckId);
        Assert.Equal(1, summary.Decks[1].DueCount);
        Assert.Equal(1, summary.Decks[1].NewCount);
    }
}

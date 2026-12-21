using StudyFlow.Application.Modules.Cards;
using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Domain.Modules.Cards;

namespace StudyFlow.Application.Tests.Cards;

/// <summary>US-21 AC 6, 7, 11 va US-41 AC 1, 2: sap xep tieng Viet, moc ngay tu IClock/IOwnerSettings, mot truy van gom nhom va todayQueue.</summary>
public sealed class ListDecksTests
{
    private readonly FakeDeckRepository repository = new();
    private readonly FakeCardRepository cards = new();

    [Fact]
    public async Task ListDecks_SortsByVietnameseName_AndQueriesCountsOnce()
    {
        var reviewLogs = new FakeReviewLogRepository(cards);
        repository.Seed("Toán");
        var hoa = repository.Seed("Hóa", counts: new DeckCounts(10, 5, 3, 3, LearningDue: 1));
        repository.Seed("Địa lý");
        repository.Seed("Anh");
        var clock = new FakeCardsClock(new DateTime(2026, 12, 9, 10, 0, 0, DateTimeKind.Utc));
        var useCase = new ListDecks(repository, reviewLogs, clock, new FakeCardsOwnerSettings("Asia/Ho_Chi_Minh"));

        var list = await useCase.HandleAsync(CancellationToken.None);

        Assert.Equal(["Anh", "Địa lý", "Hóa", "Toán"], list.Select(d => d.Name));
        Assert.Equal(1, repository.CountsQueryCount);
        Assert.Equal(new DateTime(2026, 12, 9, 17, 0, 0, DateTimeKind.Utc), repository.LastNextLearningDayStartUtc);

        var hoaDto = list.Single(d => d.Id == hoa.Id);
        Assert.Equal(new DeckCountsDto(10, 5, 3, 3), hoaDto.Counts);
        Assert.Equal(new DeckTodayQueueDto(10, 1, 2), hoaDto.TodayQueue);

        var anhDto = list.Single(d => d.Name == "Anh");
        Assert.Equal(new DeckCountsDto(0, 0, 0, 0), anhDto.Counts);
        Assert.Equal(new DeckTodayQueueDto(0, 0, 0), anhDto.TodayQueue);
    }

    [Fact]
    public async Task ListDecks_AppliesDailyLimitsFromTodayReviewLogsToTodayQueue()
    {
        var reviewLogs = new FakeReviewLogRepository(cards);
        var nowUtc = new DateTime(2026, 12, 9, 10, 0, 0, DateTimeKind.Utc);
        var deck = repository.Seed("IELTS", newPerDay: 20, reviewPerDay: 6, counts: new DeckCounts(30, 6, 4, 8, LearningDue: 3));

        // 2 the moi (IntervalBefore = 0) va 1 the on (IntervalBefore > 0) da hoc hom nay.
        var c1 = cards.Seed(deck.Id, "Q1", "A1", nowUtc);
        var c2 = cards.Seed(deck.Id, "Q2", "A2", nowUtc);
        var c3 = cards.Seed(deck.Id, "Q3", "A3", nowUtc);
        reviewLogs.Seed(c1.Id, ReviewGrade.Good, nowUtc.AddMinutes(-20), intervalBefore: 0, intervalAfter: 1);
        reviewLogs.Seed(c2.Id, ReviewGrade.Easy, nowUtc.AddMinutes(-15), intervalBefore: 0, intervalAfter: 4);
        reviewLogs.Seed(c3.Id, ReviewGrade.Good, nowUtc.AddMinutes(-10), intervalBefore: 6, intervalAfter: 15);

        var useCase = new ListDecks(repository, reviewLogs, new FakeCardsClock(nowUtc), new FakeCardsOwnerSettings("Asia/Ho_Chi_Minh"));

        var list = await useCase.HandleAsync(CancellationToken.None);
        var dto = Assert.Single(list);

        Assert.Equal(new DeckCountsDto(30, 6, 4, 8), dto.Counts);
        Assert.Equal(new DeckTodayQueueDto(New: 18, Learn: 3, Due: 2), dto.TodayQueue);
    }

    [Fact]
    public async Task ListDecks_UsesOwnerTimeZoneForCutoff()
    {
        var reviewLogs = new FakeReviewLogRepository(cards);
        repository.Seed("Từ vựng");
        var clock = new FakeCardsClock(new DateTime(2026, 12, 9, 23, 30, 0, DateTimeKind.Utc));
        var useCase = new ListDecks(repository, reviewLogs, clock, new FakeCardsOwnerSettings("UTC"));

        await useCase.HandleAsync(CancellationToken.None);

        Assert.Equal(new DateTime(2026, 12, 10, 0, 0, 0, DateTimeKind.Utc), repository.LastNextLearningDayStartUtc);
    }

    [Fact]
    public async Task GetDeck_ReturnsCountsAndTodayQueue_AndMissingThrowsNotFound()
    {
        var reviewLogs = new FakeReviewLogRepository(cards);
        var deck = repository.Seed("Vật lý", newPerDay: 1, reviewPerDay: 2, counts: new DeckCounts(2, 1, 4, 3, LearningDue: 1));
        var clock = new FakeCardsClock(new DateTime(2026, 12, 9, 10, 0, 0, DateTimeKind.Utc));
        var useCase = new GetDeck(repository, reviewLogs, clock, new FakeCardsOwnerSettings());

        var dto = await useCase.HandleAsync(deck.Id, CancellationToken.None);

        Assert.Equal("Vật lý", dto.Name);
        Assert.Equal(new DeckCountsDto(2, 1, 4, 3), dto.Counts);
        Assert.Equal(new DeckTodayQueueDto(New: 1, Learn: 1, Due: 1), dto.TodayQueue);
        await Assert.ThrowsAsync<NotFoundException>(() => useCase.HandleAsync(Guid.NewGuid(), CancellationToken.None));
    }
}

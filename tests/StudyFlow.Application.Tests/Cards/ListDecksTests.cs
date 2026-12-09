using StudyFlow.Application.Modules.Cards;
using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Domain.Modules.Cards;

namespace StudyFlow.Application.Tests.Cards;

/// <summary>US-21 AC 6, 7, 11: sap xep tieng Viet, moc ngay tu IClock/IOwnerSettings, mot truy van gom nhom.</summary>
public sealed class ListDecksTests
{
    private readonly FakeDeckRepository repository = new();

    [Fact]
    public async Task ListDecks_SortsByVietnameseName_AndQueriesCountsOnce()
    {
        repository.Seed("Toán");
        var hoa = repository.Seed("Hóa", counts: new DeckCounts(10, 5, 3, 3));
        repository.Seed("Địa lý");
        repository.Seed("Anh");
        var clock = new FakeCardsClock(new DateTime(2026, 12, 9, 10, 0, 0, DateTimeKind.Utc));
        var useCase = new ListDecks(repository, clock, new FakeCardsOwnerSettings("Asia/Ho_Chi_Minh"));

        var list = await useCase.HandleAsync(CancellationToken.None);

        Assert.Equal(["Anh", "Địa lý", "Hóa", "Toán"], list.Select(d => d.Name));
        Assert.Equal(1, repository.CountsQueryCount);
        Assert.Equal(new DateTime(2026, 12, 9, 17, 0, 0, DateTimeKind.Utc), repository.LastNextLearningDayStartUtc);

        var hoaDto = list.Single(d => d.Id == hoa.Id);
        Assert.Equal(new DeckCountsDto(10, 5, 3, 3), hoaDto.Counts);

        var anhDto = list.Single(d => d.Name == "Anh");
        Assert.Equal(new DeckCountsDto(0, 0, 0, 0), anhDto.Counts);
    }

    [Fact]
    public async Task ListDecks_UsesOwnerTimeZoneForCutoff()
    {
        repository.Seed("Từ vựng");
        // 2026-12-09T23:30:00Z o UTC la 2026-12-09 (truoc 00:00), ngay ke tiep la 2026-12-10T00:00:00Z.
        // O Asia/Ho_Chi_Minh (+07) luc do da la 2026-12-10 06:30, ngay ke tiep la 2026-12-10T17:00:00Z.
        var clock = new FakeCardsClock(new DateTime(2026, 12, 9, 23, 30, 0, DateTimeKind.Utc));
        var useCase = new ListDecks(repository, clock, new FakeCardsOwnerSettings("UTC"));

        await useCase.HandleAsync(CancellationToken.None);

        Assert.Equal(new DateTime(2026, 12, 10, 0, 0, 0, DateTimeKind.Utc), repository.LastNextLearningDayStartUtc);
    }

    [Fact]
    public async Task GetDeck_ReturnsCounts_AndMissingThrowsNotFound()
    {
        var deck = repository.Seed("Vật lý", counts: new DeckCounts(2, 1, 4, 1));
        var clock = new FakeCardsClock(new DateTime(2026, 12, 9, 10, 0, 0, DateTimeKind.Utc));
        var useCase = new GetDeck(repository, clock, new FakeCardsOwnerSettings());

        var dto = await useCase.HandleAsync(deck.Id, CancellationToken.None);

        Assert.Equal("Vật lý", dto.Name);
        Assert.Equal(new DeckCountsDto(2, 1, 4, 1), dto.Counts);
        await Assert.ThrowsAsync<NotFoundException>(() => useCase.HandleAsync(Guid.NewGuid(), CancellationToken.None));
    }
}

using StudyFlow.Application.Modules.Cards;
using StudyFlow.Application.Modules.Platform.Ports;

namespace StudyFlow.Application.Tests.Cards;

/// <summary>US-22 AC 9, 10: phan trang, tim kiem co thoat ky tu dac biet, kiem tra q/page/pageSize.</summary>
public sealed class ListCardsTests
{
    private readonly FakeDeckRepository decks = new();
    private readonly FakeCardRepository cards = new();

    [Fact]
    public async Task ListCards_PaginatesAndEscapesQuery()
    {
        var deck = decks.Seed("IELTS");
        var now = new DateTime(2026, 12, 10, 9, 0, 0, DateTimeKind.Utc);
        cards.Seed(deck.Id, "100% đạt", "A", now);
        cards.Seed(deck.Id, "1000 điểm", "B", now);
        var useCase = new ListCards(decks, cards);

        var pageResult = await useCase.HandleAsync(deck.Id, "  100%  ", page: 1, pageSize: 50, CancellationToken.None);

        Assert.Equal("%100\\%%", cards.LastLikePattern);
        Assert.Equal(1, cards.LastPage);
        Assert.Equal(50, cards.LastPageSize);
        Assert.Equal(1, pageResult.TotalItems);
        Assert.Single(pageResult.Items);
        Assert.Equal("100% đạt", pageResult.Items[0].Front);
    }

    [Fact]
    public async Task ListCards_BlankQuery_PassesNullPattern()
    {
        var deck = decks.Seed("IELTS");
        var useCase = new ListCards(decks, cards);

        await useCase.HandleAsync(deck.Id, "   ", page: 1, pageSize: 50, CancellationToken.None);

        Assert.Null(cards.LastLikePattern);
    }

    [Fact]
    public async Task ListCards_MissingDeck_ThrowsNotFound()
    {
        var useCase = new ListCards(decks, cards);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            useCase.HandleAsync(Guid.NewGuid(), null, 1, 50, CancellationToken.None));
    }

    [Theory]
    [InlineData(0, 50, null, "page")]
    [InlineData(1, 0, null, "pageSize")]
    [InlineData(1, 201, null, "pageSize")]
    public async Task ListCards_InvalidPageOrPageSize_ThrowsValidationFailed(
        int page, int pageSize, string? q, string expectedField)
    {
        var deck = decks.Seed("IELTS");
        var useCase = new ListCards(decks, cards);

        var ex = await Assert.ThrowsAsync<ValidationFailedException>(() =>
            useCase.HandleAsync(deck.Id, q, page, pageSize, CancellationToken.None));

        Assert.Contains(expectedField, ex.Errors.Keys);
    }

    [Fact]
    public async Task ListCards_QueryOver200Chars_ThrowsValidationFailedOnQ()
    {
        var deck = decks.Seed("IELTS");
        var useCase = new ListCards(decks, cards);

        var ex = await Assert.ThrowsAsync<ValidationFailedException>(() =>
            useCase.HandleAsync(deck.Id, new string('a', 201), 1, 50, CancellationToken.None));

        Assert.Equal(["q"], ex.Errors.Keys);
    }

    [Fact]
    public async Task GetCard_ReturnsCard_AndMissingThrowsNotFound()
    {
        var card = cards.Seed(Guid.NewGuid(), "front", "back", DateTime.UtcNow);
        var useCase = new GetCard(cards);

        var dto = await useCase.HandleAsync(card.Id, CancellationToken.None);

        Assert.Equal(card.Id, dto.Id);
        await Assert.ThrowsAsync<NotFoundException>(() => useCase.HandleAsync(Guid.NewGuid(), CancellationToken.None));
    }
}

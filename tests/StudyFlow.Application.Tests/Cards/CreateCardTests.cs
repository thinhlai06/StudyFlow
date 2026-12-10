using StudyFlow.Application.Modules.Cards;
using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Domain.Modules.Cards;

namespace StudyFlow.Application.Tests.Cards;

/// <summary>US-22 AC 2, 3, 6, 11: tao the moi, kiem tra noi dung, bo khong ton tai, tran 5.000 the (R9).</summary>
public sealed class CreateCardTests
{
    private static readonly DateTime NowUtc = new(2026, 12, 10, 9, 0, 0, DateTimeKind.Utc);
    private readonly FakeDeckRepository decks = new();
    private readonly FakeCardRepository cards = new();
    private readonly FakeCardsClock clock = new(NowUtc);

    [Fact]
    public async Task ValidInput_CreatesNewCardWithSm2DefaultsAndClockDueAt()
    {
        var deck = decks.Seed("IELTS");
        var useCase = new CreateCard(decks, cards, clock);

        var dto = await useCase.HandleAsync(deck.Id, new CardInput("  ubiquitous ", " phổ biến\r\n- khắp nơi "), CancellationToken.None);

        Assert.NotEqual(Guid.Empty, dto.Id);
        Assert.Equal(deck.Id, dto.DeckId);
        Assert.Equal("ubiquitous", dto.Front);
        Assert.Equal("phổ biến\n- khắp nơi", dto.Back);
        Assert.Equal("New", dto.State);
        Assert.Equal(2.50m, dto.Ease);
        Assert.Equal(0, dto.IntervalDays);
        Assert.Equal(0, dto.Reps);
        Assert.Equal(0, dto.Lapses);
        Assert.Equal(NowUtc, dto.DueAt);
        Assert.Equal(1, cards.WriteCount);
    }

    [Fact]
    public async Task MissingDeck_ThrowsNotFound()
    {
        var useCase = new CreateCard(decks, cards, clock);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            useCase.HandleAsync(Guid.NewGuid(), new CardInput("front", "back"), CancellationToken.None));
        Assert.Equal(0, cards.WriteCount);
    }

    [Fact]
    public async Task BlankFrontAndTooLongBack_ThrowsValidationFailedOnBothFields()
    {
        var deck = decks.Seed("IELTS");
        var useCase = new CreateCard(decks, cards, clock);

        var ex = await Assert.ThrowsAsync<ValidationFailedException>(() =>
            useCase.HandleAsync(deck.Id, new CardInput("   ", new string('a', 2001)), CancellationToken.None));

        Assert.Equal(["back", "front"], ex.Errors.Keys.Order());
        Assert.Equal(0, cards.WriteCount);
    }

    [Fact]
    public async Task OwnerAt5000Cards_ThrowsLimitExceeded_And4999Succeeds()
    {
        var deck = decks.Seed("IELTS");
        var useCase = new CreateCard(decks, cards, clock);

        cards.FakeTotalCardCountOffset = CardRules.MaxCardsPerOwner;
        var ex = await Assert.ThrowsAsync<LimitExceededException>(() =>
            useCase.HandleAsync(deck.Id, new CardInput("front", "back"), CancellationToken.None));
        Assert.Contains("5.000", ex.Message, StringComparison.Ordinal);
        Assert.Equal(0, cards.WriteCount);

        cards.FakeTotalCardCountOffset = CardRules.MaxCardsPerOwner - 1;
        var created = await useCase.HandleAsync(deck.Id, new CardInput("front", "back"), CancellationToken.None);
        Assert.Equal("front", created.Front);
        Assert.Equal(1, cards.WriteCount);
    }
}

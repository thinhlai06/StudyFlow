using StudyFlow.Application.Modules.Cards;
using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Domain.Modules.Cards;

namespace StudyFlow.Application.Tests.Cards;

/// <summary>US-23 AC 4, 5, 6, 7, 8, 10: chinh sach trung Skip/AddAnyway, tran 5.000 the (R9) nguyen tu, tran 1.000 dong.</summary>
public sealed class ImportCardsTests
{
    private static readonly DateTime NowUtc = new(2026, 12, 10, 9, 0, 0, DateTimeKind.Utc);
    private readonly FakeDeckRepository decks = new();
    private readonly FakeCardRepository cards = new();
    private readonly FakeCardsClock clock = new(NowUtc);

    [Fact]
    public async Task SkipPolicy_AddsUniqueValidCardsInOneBatch_AndCountsDuplicatesPlusErrorsInSkipped()
    {
        var deck = decks.Seed("IELTS");
        cards.Seed(deck.Id, "Apple", "táo cũ", NowUtc.AddDays(-1));
        var useCase = new ImportCards(decks, cards, clock);

        var text = "apple\ttáo mới\nbanana\tchuối\nBANANA\tchuối nữa\nbad line\ncherry\tanh đào";
        var result = await useCase.HandleAsync(
            deck.Id,
            new CardImportInput(text, ImportSeparator.Tab, DuplicatePolicy.Skip),
            CancellationToken.None);

        Assert.Equal(2, result.Added);
        Assert.Equal(3, result.Skipped);
        Assert.Equal(1, cards.BatchWriteCount);
        Assert.Equal(3, cards.All.Count);
        var added = cards.All.Where(c => c.DueAt == NowUtc).ToList();
        Assert.Equal(["banana", "cherry"], added.Select(c => c.Front));
        Assert.All(added, c =>
        {
            Assert.Equal(CardState.New, c.State);
            Assert.Equal(Card.InitialEase, c.Ease);
            Assert.Equal(0, c.IntervalDays);
            Assert.Equal(NowUtc, c.DueAt);
        });
    }

    [Fact]
    public async Task AddAnywayPolicy_AddsDuplicateCardsToo_AndOnlyErrorLinesCountInSkipped()
    {
        var deck = decks.Seed("IELTS");
        cards.Seed(deck.Id, "Apple", "táo cũ", NowUtc.AddDays(-1));
        var useCase = new ImportCards(decks, cards, clock);

        var text = "apple\ttáo mới\nbanana\tchuối\nBANANA\tchuối nữa\nbad line";
        var result = await useCase.HandleAsync(
            deck.Id,
            new CardImportInput(text, ImportSeparator.Tab, DuplicatePolicy.AddAnyway),
            CancellationToken.None);

        Assert.Equal(3, result.Added);
        Assert.Equal(1, result.Skipped);
        Assert.Equal(1, cards.BatchWriteCount);
        Assert.Equal(4, cards.All.Count);
    }

    [Fact]
    public async Task Exceeding5000OwnerLimit_ThrowsLimitExceeded_AndWritesZeroCards()
    {
        var deck = decks.Seed("IELTS");
        cards.FakeTotalCardCountOffset = 4998;

        var useCase = new ImportCards(decks, cards, clock);

        await Assert.ThrowsAsync<LimitExceededException>(() =>
            useCase.HandleAsync(
                deck.Id,
                new CardImportInput("n1\tb1\nn2\tb2\nn3\tb3", ImportSeparator.Tab, DuplicatePolicy.Skip),
                CancellationToken.None));

        Assert.Equal(0, cards.WriteCount);
        Assert.Empty(cards.All);
    }

    [Fact]
    public async Task ExactlyAt5000OwnerLimitAfterImport_Succeeds()
    {
        var deck = decks.Seed("IELTS");
        cards.FakeTotalCardCountOffset = 4998;

        var useCase = new ImportCards(decks, cards, clock);
        var result = await useCase.HandleAsync(
            deck.Id,
            new CardImportInput("n1\tb1\nn2\tb2", ImportSeparator.Tab, DuplicatePolicy.Skip),
            CancellationToken.None);

        Assert.Equal(2, result.Added);
        Assert.Equal(2, cards.All.Count);
    }

    [Fact]
    public async Task MoreThan100ErrorLines_AllErrorsAreCountedInSkipped()
    {
        var deck = decks.Seed("IELTS");
        var useCase = new ImportCards(decks, cards, clock);
        var lines = Enumerable.Range(1, 105).Select(i => $"broken {i}").Append("valid\tok");

        var result = await useCase.HandleAsync(
            deck.Id,
            new CardImportInput(string.Join('\n', lines), ImportSeparator.Tab, DuplicatePolicy.Skip),
            CancellationToken.None);

        Assert.Equal(1, result.Added);
        Assert.Equal(105, result.Skipped);
    }

    [Fact]
    public async Task MissingDeck_ThrowsNotFound()
    {
        var useCase = new ImportCards(decks, cards, clock);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            useCase.HandleAsync(Guid.NewGuid(), new CardImportInput("a\tb", ImportSeparator.Tab), CancellationToken.None));
        Assert.Equal(0, cards.WriteCount);
    }
}

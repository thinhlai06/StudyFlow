using StudyFlow.Application.Modules.Cards;
using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Domain.Modules.Cards;

namespace StudyFlow.Application.Tests.Cards;

/// <summary>US-23 AC 2, 4, 7, 10: xem truoc nhap the khong ghi DB, dem trung va loi, chan tran 1.000 dong.</summary>
public sealed class PreviewCardImportTests
{
    private static readonly DateTime NowUtc = new(2026, 12, 10, 9, 0, 0, DateTimeKind.Utc);
    private readonly FakeDeckRepository decks = new();
    private readonly FakeCardRepository cards = new();

    [Fact]
    public async Task ValidTextWithDuplicatesAndErrors_ReturnsCountsWithoutWritingAnything()
    {
        var deck = decks.Seed("IELTS");
        cards.Seed(deck.Id, "apple", "quả táo", NowUtc);
        var useCase = new PreviewCardImport(decks, cards);

        var preview = await useCase.HandleAsync(
            deck.Id,
            new CardImportInput("APPLE\ttrái táo\nbanana\tchuối\nbroken-line", ImportSeparator.Tab),
            CancellationToken.None);

        Assert.Equal(1, preview.ValidCount);
        Assert.Equal(1, preview.DuplicateCount);
        var error = Assert.Single(preview.Errors);
        Assert.Equal(3, error.Line);
        Assert.Equal(0, cards.WriteCount);
    }

    [Fact]
    public async Task Over1000DataLines_ThrowsValidationFailedOnText()
    {
        var deck = decks.Seed("IELTS");
        var useCase = new PreviewCardImport(decks, cards);
        var text = string.Join('\n', Enumerable.Range(1, 1001).Select(i => $"front {i}\tback {i}"));

        var ex = await Assert.ThrowsAsync<ValidationFailedException>(() =>
            useCase.HandleAsync(deck.Id, new CardImportInput(text, ImportSeparator.Tab), CancellationToken.None));

        Assert.Contains("text", ex.Errors.Keys);
        Assert.Contains("Tối đa 1.000 thẻ mỗi lần.", ex.Errors["text"]);
    }

    [Fact]
    public async Task MissingDeck_ThrowsNotFound()
    {
        var useCase = new PreviewCardImport(decks, cards);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            useCase.HandleAsync(Guid.NewGuid(), new CardImportInput("a\tb", ImportSeparator.Tab), CancellationToken.None));
    }
}

using StudyFlow.Domain.Modules.Cards;

namespace StudyFlow.Domain.Tests.Cards;

/// <summary>US-22 AC 3, 4, 5, 6, 7: Card.CreateNew, NormalizeContent, ChangeContent khong doi lich on.</summary>
public sealed class CardTests
{
    private static readonly DateTime CreatedAtUtc = new(2026, 12, 10, 8, 30, 0, DateTimeKind.Utc);

    [Fact]
    public void CreateNew_InitializesSm2DefaultsAndDueAtEqualToCreatedAt()
    {
        var deckId = Guid.NewGuid();

        var card = Card.CreateNew(deckId, "  ubiquitous  ", "  khắp nơi\r\n- ví dụ  ", CreatedAtUtc);

        Assert.NotEqual(Guid.Empty, card.Id);
        Assert.Equal(deckId, card.DeckId);
        Assert.Equal("ubiquitous", card.Front);
        Assert.Equal("khắp nơi\n- ví dụ", card.Back);
        Assert.Equal(CardState.New, card.State);
        Assert.Equal(Card.InitialEase, card.Ease);
        Assert.Equal(2.50m, card.Ease);
        Assert.Equal(0, card.IntervalDays);
        Assert.Equal(0, card.Reps);
        Assert.Equal(0, card.Lapses);
        Assert.Equal(CreatedAtUtc, card.DueAt);
    }

    [Fact]
    public void CreateNew_EmptyDeckIdOrNonUtcDueAt_Throws()
    {
        Assert.Throws<ArgumentException>(() => Card.CreateNew(Guid.Empty, "front", "back", CreatedAtUtc));
        var localTime = new DateTime(2026, 12, 10, 8, 30, 0, DateTimeKind.Local);
        Assert.Throws<ArgumentException>(() => Card.CreateNew(Guid.NewGuid(), "front", "back", localTime));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t\r\n ")]
    public void NormalizeContent_BlankOrNull_IsRejected(string? input)
    {
        var error = Card.NormalizeContent(input, "Mặt trước", out var normalized);

        Assert.NotNull(error);
        Assert.Contains("Mặt trước", error, StringComparison.Ordinal);
        Assert.Equal(string.Empty, normalized);
    }

    [Fact]
    public void NormalizeContent_Exactly2000CharsAfterTrimAndNewlineNormalization_IsAccepted_And2001IsRejected()
    {
        var exact = "  " + new string('a', 1998) + "\r\n" + "b  ";
        Assert.Null(Card.NormalizeContent(exact, "Mặt trước", out var normalized));
        Assert.Equal(2000, normalized.Length);

        var tooLong = new string('a', 2001);
        var error = Card.NormalizeContent(tooLong, "Mặt sau", out _);
        Assert.NotNull(error);
        Assert.Contains("Mặt sau", error, StringComparison.Ordinal);
        Assert.Contains("2.000", error, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("abc\0def")]
    [InlineData("\0")]
    public void NormalizeContent_NulCharacter_IsRejected(string input)
    {
        var error = Card.NormalizeContent(input, "Mặt trước", out _);

        Assert.NotNull(error);
    }

    [Fact]
    public void NormalizeContent_NormalizesWindowsNewlinesAndPreservesFormattingAndHtmlAsPlainText()
    {
        var input = "  **Đậm** và <script>alert(1)</script>\r\n- mục 1\r- mục 2  ";

        Assert.Null(Card.NormalizeContent(input, "Mặt trước", out var normalized));

        Assert.Equal("**Đậm** và <script>alert(1)</script>\n- mục 1\n- mục 2", normalized);
    }

    [Fact]
    public void ChangeContent_UpdatesFrontAndBack_WithoutTouchingSchedulingFields()
    {
        var card = Card.CreateNew(Guid.NewGuid(), "cũ", "đáp án cũ", CreatedAtUtc);

        card.ChangeContent("  mặt trước mới\r\n**đậm**  ", "  mặt sau mới  ");

        Assert.Equal("mặt trước mới\n**đậm**", card.Front);
        Assert.Equal("mặt sau mới", card.Back);
        Assert.Equal(CardState.New, card.State);
        Assert.Equal(2.50m, card.Ease);
        Assert.Equal(0, card.IntervalDays);
        Assert.Equal(0, card.Reps);
        Assert.Equal(0, card.Lapses);
        Assert.Equal(CreatedAtUtc, card.DueAt);
    }

    [Fact]
    public void ChangeContent_InvalidInput_ThrowsWithoutMutatingCard()
    {
        var card = Card.CreateNew(Guid.NewGuid(), "trước", "sau", CreatedAtUtc);

        Assert.Throws<ArgumentException>(() => card.ChangeContent("   ", "mới"));
        Assert.Equal("trước", card.Front);
        Assert.Equal("sau", card.Back);
    }
}

using System.Text;
using StudyFlow.Domain.Modules.Cards;

namespace StudyFlow.Domain.Tests.Cards;

/// <summary>US-21 AC 2, 3, 4, 8: chuan hoa ten va mo ta bo the, khoang han muc moi ngay.</summary>
public sealed class DeckTests
{
    private const string TiengAnhNfc = "Tiếng Anh";
    private const string TiengAnhNfd = "Tiê\u0301ng Anh";

    [Fact]
    public void NormalizeName_DecomposedUnicode_BecomesNfc()
    {
        Assert.NotEqual(TiengAnhNfc, TiengAnhNfd);

        Assert.Null(Deck.NormalizeName(TiengAnhNfd, out var normalized));

        Assert.Equal(TiengAnhNfc, normalized);
        Assert.True(normalized.IsNormalized(NormalizationForm.FormC));
    }

    [Theory]
    [InlineData("  Tiếng Anh  ", "Tiếng Anh")]
    [InlineData("Từ   vựng   IELTS", "Từ vựng IELTS")]
    [InlineData("Từ\tvựng\nIELTS", "Từ vựng IELTS")]
    [InlineData("\u00A0Công\u00A0 thức ", "Công thức")]
    public void NormalizeName_Whitespace_IsTrimmedAndCollapsed(string input, string expected)
    {
        Assert.Null(Deck.NormalizeName(input, out var normalized));
        Assert.Equal(expected, normalized);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t\n")]
    public void NormalizeName_EmptyOrBlank_IsRejected(string? input)
    {
        var error = Deck.NormalizeName(input, out var normalized);

        Assert.NotNull(error);
        Assert.Equal(string.Empty, normalized);
    }

    [Fact]
    public void NormalizeName_100CharactersAfterNormalization_IsAccepted_And101IsRejected()
    {
        var validWithExtraSpaces = "  " + new string('a', 50) + "   " + new string('b', 49) + "  ";
        Assert.Null(Deck.NormalizeName(validWithExtraSpaces, out var normalized));
        Assert.Equal(100, normalized.Length);

        var error = Deck.NormalizeName(new string('a', 101), out _);
        Assert.NotNull(error);
        Assert.Contains("100", error, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Từ\0vựng")]
    [InlineData("Từ vựng\u0007")]
    [InlineData("Từ vựng\u007F")]
    public void NormalizeName_ControlCharacters_AreRejected(string input) =>
        Assert.NotNull(Deck.NormalizeName(input, out _));

    [Theory]
    [InlineData("Từ vựng Tiếng Việt")]
    [InlineData("日本語 N3")]
    [InlineData("H₂O, E = mc²")]
    public void NormalizeName_PreservesUnicodeAndFormulas(string input)
    {
        Assert.Null(Deck.NormalizeName(input, out var normalized));
        Assert.Equal(input, normalized);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   \t\n  ")]
    public void NormalizeDescription_EmptyOrBlank_BecomesNull(string? input)
    {
        Assert.Null(Deck.NormalizeDescription(input, out var normalized));
        Assert.Null(normalized);
    }

    [Fact]
    public void NormalizeDescription_PreservesNewlinesAndUnicode_AndEnforcesMax500()
    {
        var input = "  Dòng 1: 日本語\nDòng 2: H₂O, E = mc²  ";
        Assert.Null(Deck.NormalizeDescription(input, out var normalized));
        Assert.Equal("Dòng 1: 日本語\nDòng 2: H₂O, E = mc²", normalized);

        Assert.Null(Deck.NormalizeDescription(new string('x', 500), out var max));
        Assert.Equal(500, max?.Length);

        var tooLong = Deck.NormalizeDescription(new string('x', 501), out _);
        Assert.NotNull(tooLong);
        Assert.Contains("500", tooLong, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Ghi chú\0")]
    [InlineData("Ghi chú\u0007")]
    [InlineData("Ghi chú\u007F")]
    public void NormalizeDescription_ControlCharacters_AreRejected(string input) =>
        Assert.NotNull(Deck.NormalizeDescription(input, out _));

    [Theory]
    [InlineData(0, 0)]
    [InlineData(20, 20)]
    [InlineData(1000, 1000)]
    public void ValidateNewPerDay_WithinRange_Succeeds(int input, short expected)
    {
        Assert.Null(Deck.ValidateNewPerDay(input, out var value));
        Assert.Equal(expected, value);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(1001)]
    public void ValidateNewPerDay_OutOfRange_Fails(int input) =>
        Assert.NotNull(Deck.ValidateNewPerDay(input, out _));

    [Theory]
    [InlineData(0, 0)]
    [InlineData(200, 200)]
    [InlineData(10000, 10000)]
    public void ValidateReviewPerDay_WithinRange_Succeeds(int input, short expected)
    {
        Assert.Null(Deck.ValidateReviewPerDay(input, out var value));
        Assert.Equal(expected, value);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(10001)]
    public void ValidateReviewPerDay_OutOfRange_Fails(int input) =>
        Assert.NotNull(Deck.ValidateReviewPerDay(input, out _));

    [Fact]
    public void SingleArgConstructor_UsesDefaultLimits()
    {
        var deck = new Deck("Công thức");

        Assert.Equal("Công thức", deck.Name);
        Assert.Null(deck.Description);
        Assert.Null(deck.SubjectId);
        Assert.Equal(Deck.DefaultNewPerDay, deck.NewPerDay);
        Assert.Equal(Deck.DefaultReviewPerDay, deck.ReviewPerDay);
    }

    [Fact]
    public void Update_UpdatesAllFields_AndRejectsInvalidValues()
    {
        var subjectId = Guid.NewGuid();
        var deck = new Deck("Cũ", "Mô tả cũ", null, 20, 200);

        deck.Update("Mới", "Mô tả mới", subjectId, 30, 300);

        Assert.Equal("Mới", deck.Name);
        Assert.Equal("Mô tả mới", deck.Description);
        Assert.Equal(subjectId, deck.SubjectId);
        Assert.Equal(30, deck.NewPerDay);
        Assert.Equal(300, deck.ReviewPerDay);

        Assert.Throws<ArgumentException>(() => deck.Update(" ", null, null, 20, 200));
        Assert.Throws<ArgumentOutOfRangeException>(() => deck.Update("Mới", null, null, -1, 200));
        Assert.Throws<ArgumentOutOfRangeException>(() => deck.Update("Mới", null, null, 20, 10001));
    }
}

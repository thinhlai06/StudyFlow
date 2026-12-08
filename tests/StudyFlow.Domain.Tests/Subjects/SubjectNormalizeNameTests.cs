using StudyFlow.Domain.Modules.Subjects;

namespace StudyFlow.Domain.Tests.Subjects;

/// <summary>US-04 AC 3, 4: chuan hoa ten mon (NFC, cat, gop khoang trang) va tu choi ten sai.</summary>
public sealed class SubjectNormalizeNameTests
{
    private const string ToanNfc = "Toán";
    private const string ToanNfd = "Toa\u0301n";

    [Fact]
    public void PlainName_IsKept()
    {
        Assert.Null(Subject.NormalizeName("Toán", out var name));
        Assert.Equal("Toán", name);
    }

    [Fact]
    public void DecomposedName_BecomesNfc()
    {
        Assert.NotEqual(ToanNfc, ToanNfd);

        Assert.Null(Subject.NormalizeName(ToanNfd, out var name));

        Assert.Equal(ToanNfc, name);
        Assert.True(name.IsNormalized(System.Text.NormalizationForm.FormC));
    }

    [Theory]
    [InlineData("  Toán  ", "Toán")]
    [InlineData("Vật   lý", "Vật lý")]
    [InlineData("Vật\tlý\n", "Vật lý")]
    [InlineData("\u00A0Hóa\u00A0 học ", "Hóa học")]
    public void Whitespace_IsTrimmedAndCollapsed(string input, string expected)
    {
        Assert.Null(Subject.NormalizeName(input, out var name));
        Assert.Equal(expected, name);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t\n")]
    public void EmptyOrBlank_IsRejected(string? input)
    {
        var error = Subject.NormalizeName(input, out var name);

        Assert.NotNull(error);
        Assert.Equal(string.Empty, name);
    }

    [Fact]
    public void Exactly100Characters_IsAccepted()
    {
        Assert.Null(Subject.NormalizeName(new string('a', 100), out var name));
        Assert.Equal(100, name.Length);
    }

    [Fact]
    public void Of101Characters_IsRejected() =>
        Assert.NotNull(Subject.NormalizeName(new string('a', 101), out _));

    [Fact]
    public void LengthIsCountedAfterNormalization()
    {
        // 100 ky tu that, them khoang trang thua o hai dau va giua van hop le.
        var input = "  " + new string('a', 50) + "    " + new string('b', 49) + "  ";

        Assert.Null(Subject.NormalizeName(input, out var name));
        Assert.Equal(100, name.Length);
    }

    [Theory]
    [InlineData("To\0án")]
    [InlineData("Toán\u0007")]
    [InlineData("Toán\u007F")]
    [InlineData("\u0000")]
    public void ControlCharactersAndNul_AreRejected(string input) =>
        Assert.NotNull(Subject.NormalizeName(input, out _));

    [Fact]
    public void Errors_AreInVietnamese()
    {
        Assert.Contains("Tên môn", Subject.NormalizeName("", out _), StringComparison.Ordinal);
        Assert.Contains("100", Subject.NormalizeName(new string('a', 101), out _), StringComparison.Ordinal);
    }
}

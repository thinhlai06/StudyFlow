using StudyFlow.Domain.Modules.Subjects;

namespace StudyFlow.Domain.Tests.Subjects;

/// <summary>US-04 AC 3: server chi nhan 8 mau cua bang mau mon hoc (docs/ux/design-tokens.md).</summary>
public sealed class SubjectPaletteTests
{
    private static readonly string[] Expected =
        ["#2563EB", "#DB2777", "#059669", "#D97706", "#7C3AED", "#DC2626", "#0891B2", "#65A30D"];

    [Fact]
    public void Palette_HasTheEightColorsInOrder() => Assert.Equal(Expected, SubjectPalette.Colors);

    [Theory]
    [InlineData("#2563EB")]
    [InlineData("#DB2777")]
    [InlineData("#059669")]
    [InlineData("#D97706")]
    [InlineData("#7C3AED")]
    [InlineData("#DC2626")]
    [InlineData("#0891B2")]
    [InlineData("#65A30D")]
    public void EveryPaletteColor_IsValid(string color) => Assert.True(SubjectPalette.IsValid(color));

    [Fact]
    public void LowercaseColor_IsAcceptedAndUppercased()
    {
        Assert.True(SubjectPalette.IsValid("#2563eb"));
        Assert.True(SubjectPalette.TryNormalize("#2563eb", out var normalized));
        Assert.Equal("#2563EB", normalized);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("#000000")]
    [InlineData("#FFFFFF")]
    [InlineData("2563EB")]
    [InlineData("#2563EB ")]
    [InlineData("#2563EBFF")]
    [InlineData("red")]
    public void ColorOutsideThePalette_IsRejected(string? color)
    {
        Assert.False(SubjectPalette.IsValid(color));
        Assert.False(SubjectPalette.TryNormalize(color, out var normalized));
        Assert.Equal(string.Empty, normalized);
    }
}

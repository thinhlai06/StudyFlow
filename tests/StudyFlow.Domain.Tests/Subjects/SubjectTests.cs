using StudyFlow.Domain.Modules.Subjects;

namespace StudyFlow.Domain.Tests.Subjects;

/// <summary>US-04 AC 5: doi ten va doi mau cua mot mon.</summary>
public sealed class SubjectTests
{
    [Fact]
    public void Rename_NormalizesAndStoresTheName()
    {
        var subject = new Subject("Toán", "#2563EB");

        subject.Rename("  Vật   lý ");

        Assert.Equal("Vật lý", subject.Name);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Rename_RejectsInvalidName(string name)
    {
        var subject = new Subject("Toán", "#2563EB");

        Assert.Throws<ArgumentException>(() => subject.Rename(name));
        Assert.Equal("Toán", subject.Name);
    }

    [Fact]
    public void ChangeColor_UppercasesAPaletteColor()
    {
        var subject = new Subject("Toán", "#2563EB");

        subject.ChangeColor("#db2777");

        Assert.Equal("#DB2777", subject.ColorHex);
    }

    [Fact]
    public void ChangeColor_RejectsAColorOutsideThePalette()
    {
        var subject = new Subject("Toán", "#2563EB");

        Assert.Throws<ArgumentException>(() => subject.ChangeColor("#000000"));
        Assert.Equal("#2563EB", subject.ColorHex);
    }
}

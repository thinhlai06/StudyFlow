using StudyFlow.Domain.Modules.Platform;

namespace StudyFlow.Domain.Tests.Platform;

/// <summary>US-02: gia tri cookie la Owners.Id dang 32 hex; gia tri chua dung dinh dang hoac bang Guid.Empty coi nhu khong co.</summary>
public class OwnerCookieTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("abc")]
    [InlineData("0123456789abcdef0123456789abcde")]   // 31 ky tu
    [InlineData("0123456789abcdef0123456789abcdef0")] // 33 ky tu
    [InlineData("0123456789abcdef0123456789abcdeg")]  // khong phai hex
    [InlineData("01234567-89ab-cdef-0123-456789abcdef")] // co dau gach
    [InlineData("{0123456789abcdef0123456789abcdef}")]
    [InlineData(" 0123456789abcdef0123456789abcdef")]
    [InlineData("00000000000000000000000000000000")]  // Guid.Empty
    public void TryParse_RejectsInvalidValues(string? value)
    {
        var ok = OwnerCookie.TryParse(value, out var id);

        Assert.False(ok);
        Assert.Equal(Guid.Empty, id);
    }

    [Theory]
    [InlineData("0123456789abcdef0123456789abcdef")]
    [InlineData("0123456789ABCDEF0123456789ABCDEF")]
    public void TryParse_AcceptsThirtyTwoHexCharacters(string value)
    {
        var ok = OwnerCookie.TryParse(value, out var id);

        Assert.True(ok);
        Assert.NotEqual(Guid.Empty, id);
    }

    [Fact]
    public void Format_ProducesLowercaseThirtyTwoHexAndRoundTrips()
    {
        var id = Guid.NewGuid();

        var text = OwnerCookie.Format(id);

        Assert.Equal(32, text.Length);
        Assert.Matches("^[0-9a-f]{32}$", text);
        Assert.True(OwnerCookie.TryParse(text, out var parsed));
        Assert.Equal(id, parsed);
    }

    [Fact]
    public void NewId_IsNotEmptyAndDiffersEachCall()
    {
        var ids = Enumerable.Range(0, 100).Select(_ => OwnerCookie.NewId()).ToList();

        Assert.DoesNotContain(Guid.Empty, ids);
        Assert.Equal(ids.Count, ids.Distinct().Count());
    }
}

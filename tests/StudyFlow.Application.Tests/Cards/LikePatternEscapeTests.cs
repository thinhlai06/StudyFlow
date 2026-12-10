using StudyFlow.Application.Modules.Cards;

namespace StudyFlow.Application.Tests.Cards;

/// <summary>US-22 AC 10: thoat ky tu dac biet cua ILIKE (\\, %, _).</summary>
public sealed class LikePatternEscapeTests
{
    [Theory]
    [InlineData("ubiq", "ubiq")]
    [InlineData("100%", "100\\%")]
    [InlineData("a_b", "a\\_b")]
    [InlineData("a\\b", "a\\\\b")]
    [InlineData("%\\_test", "\\%\\\\\\_test")]
    public void Escape_EscapesBackslashPercentAndUnderscore(string input, string expected) =>
        Assert.Equal(expected, LikePattern.Escape(input));

    [Fact]
    public void Contains_WrapsEscapedTermWithWildcards() =>
        Assert.Equal("%100\\%%", LikePattern.Contains("100%"));
}

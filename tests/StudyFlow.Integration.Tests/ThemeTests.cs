using System.Text.RegularExpressions;

namespace StudyFlow.Integration.Tests;

/// <summary>US-09: dark Bootstrap token mapping, shared control contrast, sidebar toggle and theme-toggle.js.</summary>
public sealed partial class ThemeTests(StudyFlowWebFactory factory) : IClassFixture<StudyFlowWebFactory>
{
    [GeneratedRegex(@"\[data-bs-theme=""dark""\]\s*\{(?<body>[^}]*)\}", RegexOptions.Singleline)]
    private static partial Regex DarkThemeBlock();

    [GeneratedRegex(@"\.sf-theme-toggle\s*\{(?<body>[^}]*)\}", RegexOptions.Singleline)]
    private static partial Regex ThemeToggleRule();

    [Fact]
    public async Task TokensCss_MapsBootstrapDarkThemeVariablesToStudyFlowTokens()
    {
        using var client = factory.CreateClient();

        var css = await client.GetStringAsync("/css/tokens.css");
        var match = DarkThemeBlock().Match(css);

        Assert.True(match.Success, "Missing [data-bs-theme=\"dark\"] block in tokens.css");
        var darkBlock = match.Groups["body"].Value;
        Assert.Contains("--bs-body-bg: var(--sf-bg);", darkBlock, StringComparison.Ordinal);
        Assert.Contains("--bs-body-color: var(--sf-text);", darkBlock, StringComparison.Ordinal);
        Assert.Contains("--bs-secondary-color: var(--sf-muted);", darkBlock, StringComparison.Ordinal);
        Assert.Contains("--bs-secondary-bg: var(--sf-surface-alt);", darkBlock, StringComparison.Ordinal);
        Assert.Contains("--bs-tertiary-bg: var(--sf-surface-alt);", darkBlock, StringComparison.Ordinal);
        Assert.Contains("--bs-border-color: var(--sf-border);", darkBlock, StringComparison.Ordinal);
        Assert.Contains("--bs-primary: var(--sf-primary);", darkBlock, StringComparison.Ordinal);
        Assert.Contains("--bs-link-color: var(--sf-primary-text);", darkBlock, StringComparison.Ordinal);
        Assert.Contains("--bs-link-hover-color: var(--sf-primary-text);", darkBlock, StringComparison.Ordinal);
        Assert.Contains("--bs-emphasis-color: var(--sf-text);", darkBlock, StringComparison.Ordinal);
    }

    [Fact]
    public async Task SiteCss_EnforcesControlBorderAndDarkSurfaceTokens()
    {
        using var client = factory.CreateClient();

        var css = await client.GetStringAsync("/css/site.css");

        Assert.Matches(@"\.form-control[^}]*var\(--sf-border-control\)", css);
        Assert.Matches(@"\.form-check-input[^}]*var\(--sf-border-control\)", css);
        Assert.Matches(@"\.modal-content[^}]*var\(--sf-surface\)", css);

        var toggleMatch = ThemeToggleRule().Match(css);
        Assert.True(toggleMatch.Success, "Missing .sf-theme-toggle rule in site.css");
        var toggleBody = toggleMatch.Groups["body"].Value;
        Assert.Contains("min-height: 44px", toggleBody, StringComparison.Ordinal);
        Assert.Contains("margin-top: auto", toggleBody, StringComparison.Ordinal);
    }
}

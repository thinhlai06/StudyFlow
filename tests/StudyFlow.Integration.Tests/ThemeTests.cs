using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace StudyFlow.Integration.Tests;

/// <summary>US-09: dark Bootstrap token mapping, shared control contrast, sidebar toggle and theme-toggle.js.</summary>
public sealed partial class ThemeTests(StudyFlowWebFactory factory) : IClassFixture<StudyFlowWebFactory>
{
    public static TheoryData<string> SidebarPages =>
    [
        "/",
        "/lich",
        "/plan",
        "/viec",
        "/the",
        "/tap-trung",
        "/mon-hoc",
        "/cai-dat",
    ];

    [GeneratedRegex(@"\[data-bs-theme=""dark""\]\s*\{(?<body>[^}]*)\}", RegexOptions.Singleline)]
    private static partial Regex DarkThemeBlock();

    [GeneratedRegex(@"\.sf-theme-toggle\s*\{(?<body>[^}]*)\}", RegexOptions.Singleline)]
    private static partial Regex ThemeToggleRule();

    [GeneratedRegex(@"\.btn-outline-primary\s*\{(?<body>[^}]*)\}", RegexOptions.Singleline)]
    private static partial Regex OutlinePrimaryRule();

    [GeneratedRegex(@"\.btn-outline-secondary\s*\{(?<body>[^}]*)\}", RegexOptions.Singleline)]
    private static partial Regex OutlineSecondaryRule();

    [GeneratedRegex(@"\.btn-outline-danger\s*\{(?<body>[^}]*)\}", RegexOptions.Singleline)]
    private static partial Regex OutlineDangerRule();

    [GeneratedRegex(@"\.modal-content\s*\{(?<body>[^}]*)\}", RegexOptions.Singleline)]
    private static partial Regex ModalContentRule();

    [GeneratedRegex(@"\.toast\s*\{(?<body>[^}]*)\}", RegexOptions.Singleline)]
    private static partial Regex ToastRule();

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
        Assert.Matches(@"\.form-check-input:focus\s*\{[^}]*border-color:\s*var\(--sf-primary\)", css);
        Assert.Matches(@"\.form-switch\s+\.form-check-input:not\(:checked\)[^{]*\{[^}]*%2364748B", css);
        Assert.Matches(@"\[data-bs-theme=""dark""\]\s*\.form-switch\s+\.form-check-input:not\(:checked\)[^{]*\{[^}]*%23A3ACC7", css);
        Assert.Matches(@"\.text-secondary\s*\{[^}]*color:\s*var\(--sf-muted\)\s*!important", css);

        var modalMatch = ModalContentRule().Match(css);
        Assert.True(modalMatch.Success, "Missing .modal-content rule in site.css");
        var modalBody = modalMatch.Groups["body"].Value;
        Assert.Contains("var(--sf-surface)", modalBody, StringComparison.Ordinal);
        Assert.Contains("--bs-modal-border-color: var(--sf-border-strong);", modalBody, StringComparison.Ordinal);
        Assert.Contains("border-color: var(--sf-border-strong);", modalBody, StringComparison.Ordinal);

        var toastMatch = ToastRule().Match(css);
        Assert.True(toastMatch.Success, "Missing .toast rule in site.css");
        Assert.Contains("--bs-toast-border-color: var(--sf-border-control);", toastMatch.Groups["body"].Value, StringComparison.Ordinal);

        var outlinePrimaryMatch = OutlinePrimaryRule().Match(css);
        Assert.True(outlinePrimaryMatch.Success, "Missing .btn-outline-primary rule in site.css");
        var outlinePrimaryBody = outlinePrimaryMatch.Groups["body"].Value;
        Assert.Contains("--bs-btn-border-color: var(--sf-primary);", outlinePrimaryBody, StringComparison.Ordinal);
        Assert.Contains("--bs-btn-hover-border-color: var(--sf-primary-text);", outlinePrimaryBody, StringComparison.Ordinal);
        Assert.Contains("--bs-btn-active-border-color: var(--sf-primary-text);", outlinePrimaryBody, StringComparison.Ordinal);

        var outlineSecondaryMatch = OutlineSecondaryRule().Match(css);
        Assert.True(outlineSecondaryMatch.Success, "Missing .btn-outline-secondary rule in site.css");
        Assert.Contains("--bs-btn-border-color: var(--sf-border-control);", outlineSecondaryMatch.Groups["body"].Value, StringComparison.Ordinal);

        var outlineDangerMatch = OutlineDangerRule().Match(css);
        Assert.True(outlineDangerMatch.Success, "Missing .btn-outline-danger rule in site.css");
        var outlineDangerBody = outlineDangerMatch.Groups["body"].Value;
        Assert.Contains("--bs-btn-color: var(--sf-danger-text);", outlineDangerBody, StringComparison.Ordinal);
        Assert.Contains("--bs-btn-bg: var(--sf-surface);", outlineDangerBody, StringComparison.Ordinal);
        Assert.Contains("--bs-btn-border-color: var(--sf-danger);", outlineDangerBody, StringComparison.Ordinal);
        Assert.Contains("--bs-btn-hover-bg: var(--sf-danger-tint);", outlineDangerBody, StringComparison.Ordinal);
        Assert.Contains("--bs-btn-hover-border-color: var(--sf-danger-text);", outlineDangerBody, StringComparison.Ordinal);

        var toggleMatch = ThemeToggleRule().Match(css);
        Assert.True(toggleMatch.Success, "Missing .sf-theme-toggle rule in site.css");
        var toggleBody = toggleMatch.Groups["body"].Value;
        Assert.Contains("min-height: 44px", toggleBody, StringComparison.Ordinal);
        Assert.Contains("margin-top: auto", toggleBody, StringComparison.Ordinal);
        Assert.Contains("border: 1px solid var(--sf-border-strong);", toggleBody, StringComparison.Ordinal);

        Assert.Matches(@"html\[data-bs-theme=""dark""\]\s+\.sf-theme-icon-dark\s*\{\s*display:\s*none;", css);
        Assert.Matches(@"html:not\(\[data-bs-theme=""dark""\]\)\s+\.sf-theme-icon-light\s*\{\s*display:\s*none;", css);
        Assert.DoesNotMatch(@"(?m)^\s*:not\(\[data-bs-theme=""dark""\]\)\s+\.sf-theme-icon-light\b", css);
    }

    [Theory]
    [MemberData(nameof(SidebarPages))]
    public async Task EverySidebarPage_ContainsThemeToggleButtonAndLoadsThemeInitBeforeCss(string path)
    {
        using var client = factory.CreateClient();

        var html = await client.GetStringAsync(path);

        Assert.Contains("id=\"sf-theme-toggle\"", html, StringComparison.Ordinal);
        Assert.Contains("data-sf-theme-toggle", html, StringComparison.Ordinal);
        Assert.Matches(@"<button\b(?=[^>]*\bid=""sf-theme-toggle"")(?=[^>]*\btype=""button"")", html);
        Assert.Contains("Giao diện tối", html, StringComparison.Ordinal);
        Assert.Contains("bi-moon-stars", html, StringComparison.Ordinal);
        Assert.Contains("bi-sun", html, StringComparison.Ordinal);

        var headEnd = html.IndexOf("</head>", StringComparison.Ordinal);
        Assert.True(headEnd > 0, "Missing </head>");
        var themeInitIndex = html.IndexOf("/js/theme-init.js?v=", StringComparison.Ordinal);
        var bootstrapCssIndex = html.IndexOf("/lib/bootstrap/dist/css/bootstrap.min.css", StringComparison.Ordinal);
        var tokensCssIndex = html.IndexOf("/css/tokens.css", StringComparison.Ordinal);
        Assert.True(themeInitIndex > 0 && themeInitIndex < headEnd, "theme-init.js must be in <head>");
        Assert.True(themeInitIndex < bootstrapCssIndex, "theme-init.js must load before bootstrap.min.css");
        Assert.True(themeInitIndex < tokensCssIndex, "theme-init.js must load before tokens.css");

        Assert.Matches(@"/js/theme-toggle\.js\?v=[A-Za-z0-9_-]+", html);
    }

    [Fact]
    public async Task BareLayout_DoesNotRenderSidebarToggle_ButLoadsThemeInit()
    {
        using var production = factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Production");
            builder.ConfigureServices(services => services.AddControllers().AddApplicationPart(typeof(ThrowingController).Assembly));
        });
        using var client = production.CreateClient();

        using var response = await client.GetAsync("/test-throw");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Matches(@"/js/theme-init\.js\?v=[A-Za-z0-9_-]+", html);
        Assert.DoesNotContain("sf-theme-toggle", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ThemeToggleScript_IsServedWithStorageFallbackOsListenerMultiTabAndCustomEvent()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/js/theme-toggle.js");
        var js = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("'sf-theme'", js, StringComparison.Ordinal);
        Assert.Contains("prefers-color-scheme", js, StringComparison.Ordinal);
        Assert.Contains("'storage'", js, StringComparison.Ordinal);
        Assert.Contains("'sf:theme-change'", js, StringComparison.Ordinal);
        Assert.Contains("try", js, StringComparison.Ordinal);
        Assert.Contains("catch", js, StringComparison.Ordinal);
        Assert.Contains("readSavedTheme() || systemTheme()", js, StringComparison.Ordinal);
    }
}

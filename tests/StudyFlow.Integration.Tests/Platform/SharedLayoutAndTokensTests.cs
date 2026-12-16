using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace StudyFlow.Integration.Tests.Platform;

public sealed class SharedLayoutAndTokensTests(PostgresDatabaseFixture db) : IClassFixture<PostgresDatabaseFixture>, IDisposable
{
    private readonly StudyFlowWebFactory factory = new(db.ConnectionString);

    public void Dispose() => factory.Dispose();

    [Fact]
    public async Task Task1_TokensAndSiteCss_IncludeGlobalHardeningRules()
    {
        using var client = factory.CreateClient();

        using var tokensRes = await client.GetAsync("/css/tokens.css");
        Assert.Equal(HttpStatusCode.OK, tokensRes.StatusCode);
        var tokens = await tokensRes.Content.ReadAsStringAsync();

        Assert.Contains("--bs-body-bg-rgb: 247, 248, 250;", tokens, StringComparison.Ordinal);
        Assert.Contains("--bs-danger-rgb: 217, 48, 37;", tokens, StringComparison.Ordinal);
        Assert.Contains("--sf-shadow-segmented:", tokens, StringComparison.Ordinal);
        Assert.Contains("[data-sf-color=\"#2563EB\"]", tokens, StringComparison.Ordinal);

        using var siteRes = await client.GetAsync("/css/site.css");
        Assert.Equal(HttpStatusCode.OK, siteRes.StatusCode);
        var site = await siteRes.Content.ReadAsStringAsync();

        Assert.Contains("[hidden] {", site, StringComparison.Ordinal);
        Assert.Contains("display: none !important;", site, StringComparison.Ordinal);
        Assert.Contains(".btn-icon-danger", site, StringComparison.Ordinal);
        Assert.Contains(".modal-header .btn-close", site, StringComparison.Ordinal);
        Assert.Contains(".sf-bare .sf-review-card", site, StringComparison.Ordinal);
        Assert.Contains("appearance: none;", site, StringComparison.Ordinal);
        Assert.Contains("prefers-reduced-motion: reduce", site, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Task2_SharedLayouts_RenderDeferredScriptsShortcutsModalWelcomeCloseAndBareThemeToggle()
    {
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });
        var homeHtml = await client.GetStringAsync("/");

        Assert.Contains("bootstrap.bundle.min.js", homeHtml, StringComparison.Ordinal);
        Assert.Contains("defer", homeHtml, StringComparison.Ordinal);
        Assert.Contains("id=\"sf-shortcuts-open\"", homeHtml, StringComparison.Ordinal);
        Assert.Contains("id=\"sf-shortcuts-modal\"", homeHtml, StringComparison.Ordinal);
        Assert.Contains("id=\"sf-welcome-close\"", homeHtml, StringComparison.Ordinal);

        using var deckRes = await client.PostAsJsonAsync("/api/decks", new { name = "Test Bare Theme" });
        deckRes.EnsureSuccessStatusCode();
        using var doc = JsonDocument.Parse(await deckRes.Content.ReadAsStringAsync());
        var deckId = doc.RootElement.GetProperty("id").GetGuid();

        var reviewHtml = await client.GetStringAsync($"/the/{deckId}/on");
        Assert.Contains("id=\"sf-theme-toggle\"", reviewHtml, StringComparison.Ordinal);
        Assert.Contains("theme-toggle.js", reviewHtml, StringComparison.Ordinal);
    }
}

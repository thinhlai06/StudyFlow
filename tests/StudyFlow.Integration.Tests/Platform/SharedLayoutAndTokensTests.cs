using System.Net;

namespace StudyFlow.Integration.Tests.Platform;

public sealed class SharedLayoutAndTokensTests(StudyFlowWebFactory factory) : IClassFixture<StudyFlowWebFactory>
{
    [Fact]
    public async Task Task1_TokensAndSiteCss_IncludeGlobalHardeningRules()
    {
        using var client = factory.CreateClient();

        using var tokensRes = await client.GetAsync("/css/tokens.css");
        Assert.Equal(HttpStatusCode.OK, tokensRes.StatusCode);
        var tokens = await tokensRes.Content.ReadAsStringAsync();

        Assert.Contains("--bs-body-bg-rgb: 245, 247, 251;", tokens, StringComparison.Ordinal);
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
}

using System.Net;
using System.Text.RegularExpressions;

namespace StudyFlow.Integration.Tests.Plans;

/// <summary>Issue #97: trang /plan dong bo he token moi va co san plans.css cho luoi the Plan.</summary>
public sealed class PlansPageMarkupTests
{
    [Fact]
    public async Task PlansPage_RendersWithVersionedStylesheetAndDesignTokens()
    {
        using var factory = new StudyFlowWebFactory();
        using var client = TestSupport.NewClient(factory);

        using var pageResponse = await client.GetAsync("/plan");
        var html = await pageResponse.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, pageResponse.StatusCode);
        Assert.Matches(new Regex(@"/plans/plans\.css\?v=[A-Za-z0-9_-]+"), html);
        Assert.Matches(new Regex(@"/plans/plans\.js\?v=[A-Za-z0-9_-]+"), html);
        Assert.Contains("data-sf-plan-filter=\"all\"", html, StringComparison.Ordinal);

        using var jsResponse = await client.GetAsync("/plans/plans.js");
        var js = await jsResponse.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, jsResponse.StatusCode);
        Assert.Contains("ArrowRight", js, StringComparison.Ordinal);
        Assert.Contains("ArrowLeft", js, StringComparison.Ordinal);
        Assert.DoesNotContain("innerHTML", js, StringComparison.Ordinal);
        Assert.DoesNotContain("document.write", js, StringComparison.Ordinal);

        using var cssResponse = await client.GetAsync("/plans/plans.css");
        var css = await cssResponse.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, cssResponse.StatusCode);
        Assert.Contains("var(--sf-", css, StringComparison.Ordinal);
        Assert.Contains(".sf-plan-grid", css, StringComparison.Ordinal);
        Assert.Contains(".sf-plan-card", css, StringComparison.Ordinal);
        Assert.Contains(".sf-plan-progress", css, StringComparison.Ordinal);
    }
}

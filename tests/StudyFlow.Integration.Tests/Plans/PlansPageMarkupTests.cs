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

    [Fact]
    public async Task Ui03_PlansPage_IsFullyVietnameseWithoutPlanOrUs13Strings()
    {
        using var factory = new StudyFlowWebFactory();
        using var client = TestSupport.NewClient(factory);

        using var response = await client.GetAsync("/plan");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("<h1 class=\"sf-page-title\">Kế hoạch</h1>", html, StringComparison.Ordinal);
        Assert.Contains("bi-flag", html, StringComparison.Ordinal);
        Assert.Contains("href=\"/lich\"", html, StringComparison.Ordinal);
        Assert.Contains("href=\"/viec\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("US-13", html, StringComparison.Ordinal);
        Assert.DoesNotContain(">Plan<", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Mỗi Plan", html, StringComparison.Ordinal);
        Assert.DoesNotContain("thẻ Plan", html, StringComparison.Ordinal);
    }
}

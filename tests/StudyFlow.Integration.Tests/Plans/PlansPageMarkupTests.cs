using System.Net;
using System.Text.RegularExpressions;

namespace StudyFlow.Integration.Tests.Plans;

/// <summary>US-13: trang /plan CRUD tieng Viet, khong dung inline style, noi dai ke hoach tren /lich va chon ke hoach tren /viec.</summary>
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

        Assert.Contains("<h1 class=\"sf-page-title\">Kế hoạch</h1>", html, StringComparison.Ordinal);
        Assert.Contains("id=\"sf-plan-add-btn\"", html, StringComparison.Ordinal);
        Assert.Contains("id=\"sf-plan-modal\"", html, StringComparison.Ordinal);
        Assert.Contains("id=\"sf-plan-delete-modal\"", html, StringComparison.Ordinal);
        Assert.Contains("data-sf-subject-picker", html, StringComparison.Ordinal);
        Assert.Contains("name=\"colorHex\"", html, StringComparison.Ordinal);
        Assert.Contains("value=\"keep\"", html, StringComparison.Ordinal);
        Assert.Contains("value=\"delete\"", html, StringComparison.Ordinal);
        Assert.Contains("bi-flag", html, StringComparison.Ordinal);
        Assert.DoesNotContain("US-13", html, StringComparison.Ordinal);
        Assert.DoesNotContain(">Plan<", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Mỗi Plan", html, StringComparison.Ordinal);
        Assert.DoesNotContain("thẻ Plan", html, StringComparison.Ordinal);
        Assert.DoesNotContain("style=\"width:", html, StringComparison.Ordinal);

        using var jsResponse = await client.GetAsync("/plans/plans.js");
        var js = await jsResponse.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, jsResponse.StatusCode);
        Assert.Contains("textContent", js, StringComparison.Ordinal);
        Assert.Contains("/api/plans", js, StringComparison.Ordinal);
        Assert.DoesNotContain("innerHTML", js, StringComparison.Ordinal);
        Assert.DoesNotContain("document.write", js, StringComparison.Ordinal);
        Assert.DoesNotContain("confirm(", js, StringComparison.Ordinal);

        using var cssResponse = await client.GetAsync("/plans/plans.css");
        var css = await cssResponse.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, cssResponse.StatusCode);
        Assert.Contains("var(--sf-", css, StringComparison.Ordinal);
        Assert.Contains(".sf-plan-grid", css, StringComparison.Ordinal);
        Assert.Contains(".sf-plan-card", css, StringComparison.Ordinal);
        Assert.Contains(".sf-plan-progress", css, StringComparison.Ordinal);
        Assert.DoesNotContain("border-left:", css, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Us13_CalendarAndTasksAssets_IntegratePlansSafely()
    {
        using var factory = new StudyFlowWebFactory();
        using var client = TestSupport.NewClient(factory);

        var calHtml = await client.GetStringAsync("/lich");
        var calJs = await client.GetStringAsync("/calendar/calendar.js");
        var calCss = await client.GetStringAsync("/calendar/calendar.css");
        Assert.Contains("data-plans-url=\"/api/plans\"", calHtml, StringComparison.Ordinal);
        Assert.Contains("sf-cal-plan-band", calJs, StringComparison.Ordinal);
        Assert.Contains("/api/plans", calJs, StringComparison.Ordinal);
        Assert.Contains(".sf-cal-plan-band", calCss, StringComparison.Ordinal);
        Assert.DoesNotContain("border-left:", calCss, StringComparison.Ordinal);

        var tasksHtml = await client.GetStringAsync("/viec");
        var tasksJs = await client.GetStringAsync("/tasks/tasks.js");
        Assert.Contains("id=\"task-planId\"", tasksHtml, StringComparison.Ordinal);
        Assert.Contains("name=\"planId\"", tasksHtml, StringComparison.Ordinal);
        Assert.Contains("/api/plans", tasksJs, StringComparison.Ordinal);
        Assert.Contains("planId", tasksJs, StringComparison.Ordinal);
    }
}

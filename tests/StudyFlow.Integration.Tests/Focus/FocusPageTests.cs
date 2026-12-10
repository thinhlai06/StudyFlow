using System.Net;
using System.Text.RegularExpressions;

namespace StudyFlow.Integration.Tests.Focus;

public sealed partial class FocusPageTests(StudyFlowWebFactory factory) : IClassFixture<StudyFlowWebFactory>
{
    [Fact]
    public async Task Ac01_RendersTheDefaultTimerModesCycleAndDailySummary()
    {
        using var client = TestSupport.NewClient(factory);
        var html = await client.GetStringAsync("/tap-trung");

        Assert.Contains("25:00", html);
        Assert.Contains("data-sf-mode=\"focus\"", html);
        Assert.Contains("data-sf-mode=\"short-break\"", html);
        Assert.Contains("data-sf-mode=\"long-break\"", html);
        Assert.Contains("Phiên 1 / 4 trước khi nghỉ dài", html);
        Assert.Contains("Hôm nay", html);
    }

    [Fact]
    public async Task Ac06_RendersSubjectPickerAndLoadsItsAssetsOnce()
    {
        using var client = TestSupport.NewClient(factory);
        var html = await client.GetStringAsync("/tap-trung");

        Assert.Contains("data-sf-subject-picker", html);
        Assert.Contains("role=\"combobox\"", html);
        Assert.Contains("name=\"subjectId\"", html);
        Assert.Single(SubjectPickerScript().Matches(html));
    }

    [Fact]
    public async Task Ac13_RendersOneHeadingAndAccessibleControlsAndServesAssets()
    {
        using var client = TestSupport.NewClient(factory);
        using var response = await client.GetAsync("/tap-trung");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Single(Heading().Matches(html));
        Assert.Contains("aria-label=\"Còn 25 phút\"", html);
        Assert.Contains("aria-label=\"Đặt lại\"", html);
        Assert.Contains("aria-label=\"Bỏ qua\"", html);
        Assert.Contains("aria-live=\"polite\"", html);
        Assert.Contains("Bắt đầu", html);
        Assert.Contains("/focus/pomodoro.js", html);
        Assert.Contains("/focus/focus.css", html);

        using var script = await client.GetAsync("/focus/pomodoro.js");
        using var style = await client.GetAsync("/focus/focus.css");
        Assert.Equal(HttpStatusCode.OK, script.StatusCode);
        Assert.Equal(HttpStatusCode.OK, style.StatusCode);
    }

    [GeneratedRegex(@"<h1\b")]
    private static partial Regex Heading();

    [GeneratedRegex(@"/subjects/subject-picker\.js")]
    private static partial Regex SubjectPickerScript();
}

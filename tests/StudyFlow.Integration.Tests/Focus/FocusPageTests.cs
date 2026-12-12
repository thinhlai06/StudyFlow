using System.Net;
using System.Text.Json;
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

    [Theory]
    [InlineData("focus.css")]
    [InlineData("pomodoro.js")]
    [InlineData("pomodoro-core.js")]
    [InlineData("pomodoro-chime.js")]
    [InlineData("pomodoro-study-log.js")]
    public async Task Ac13_PomodoroAssetsAreVersionedAndTheVersionedUrlIsServed(string file)
    {
        using var client = TestSupport.NewClient(factory);
        var html = await client.GetStringAsync("/tap-trung");
        var path = $"/focus/{file}?v=";
        var versionedUrls = VersionedFocusAsset().Matches(html).Select(match => match.Value);
        var url = Assert.Single(versionedUrls, value => value.StartsWith(path, StringComparison.Ordinal));

        using var response = await client.GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Ac13_RendersTheVersionedImportsInAnImportMapBeforeThePomodoroModule()
    {
        using var client = TestSupport.NewClient(factory);
        var html = await client.GetStringAsync("/tap-trung");
        var map = Assert.Single(ImportMap().Matches(html));
        var entry = Assert.Single(PomodoroModule().Matches(html));
        Assert.True(map.Index < entry.Index, "The browser must see the import map before the entry module.");

        using var document = JsonDocument.Parse(map.Groups[1].Value);
        var imports = document.RootElement.GetProperty("imports");
        foreach (var file in new[] { "pomodoro-core.js", "pomodoro-chime.js", "pomodoro-study-log.js" })
        {
            var path = $"/focus/{file}";
            Assert.StartsWith(path + "?v=", imports.GetProperty(path).GetString(), StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task Ac02_DiscardConfirmationUsesAnAccessibleBootstrapModal()
    {
        using var client = TestSupport.NewClient(factory);
        var html = await client.GetStringAsync("/tap-trung");

        Assert.Contains("data-sf-discard-modal", html);
        Assert.Contains("aria-labelledby=\"sf-pomodoro-discard-title\"", html);
        Assert.Contains("Bỏ phiên đang chạy?", html);
        Assert.Contains("data-sf-discard-cancel", html);
        Assert.Contains("data-sf-discard-confirm", html);
    }

    [GeneratedRegex(@"/focus/[a-z.-]+\?v=[\w-]+")]
    private static partial Regex VersionedFocusAsset();

    [GeneratedRegex("""<script\b[^>]*\btype="importmap"[^>]*>([\s\S]*?)</script>""")]
    private static partial Regex ImportMap();

    [GeneratedRegex("""<script\b(?=[^>]*\btype="module")(?=[^>]*\bsrc="/focus/pomodoro\.js\?v=[\w-]+")[^>]*>""")]
    private static partial Regex PomodoroModule();
}

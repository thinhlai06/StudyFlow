using System.Text.RegularExpressions;

namespace StudyFlow.Integration.Tests.Focus;

public sealed class FocusTaskMusicPolishTests(StudyFlowWebFactory factory) : IClassFixture<StudyFlowWebFactory>
{
    [Fact]
    public async Task Ac_FocusControlsExposeTooltipsRetryAndAccessibleProgress()
    {
        using var client = TestSupport.NewClient(factory);
        var html = await client.GetStringAsync("/tap-trung");

        Assert.Contains("title=\"Đặt lại (R)\"", html);
        Assert.Contains("title=\"Bỏ qua\"", html);
        Assert.Contains("data-sf-today-retry", html);
        Assert.Contains("data-sf-saved-notice", html);
        Assert.Contains("data-sf-settings-label", html);
        Assert.Contains("role=\"progressbar\"", html);
        Assert.Contains("class=\"progress-bar\"", html);
    }

    [Fact]
    public async Task Ac_TaskEditorShowsInlineErrorAndNativeColorRadiosAndUndo()
    {
        using var client = TestSupport.NewClient(factory);
        var html = await client.GetStringAsync("/viec");

        Assert.Contains("id=\"task-editor-error\"", html);
        Assert.Contains("id=\"task-undo\"", html);
        Assert.Equal(8, Regex.Count(html, "type=\"radio\" name=\"listColor\""));
        Assert.DoesNotContain("<select id=\"task-list-color\"", html);
        Assert.Contains("spinner-border spinner-border-sm", html);
    }

    [Fact]
    public async Task Ac_MusicAddIsAvailableAndRowsHaveKindBadge()
    {
        using var client = TestSupport.NewClient(factory);
        var html = await client.GetStringAsync("/tap-trung");

        Assert.Contains("data-music-kind", html);
        Assert.Contains("id=\"music-notice\"", html);
        Assert.Contains("class=\"btn btn-primary\"><span class=\"spinner-border spinner-border-sm\"", html);

        var css = await client.GetStringAsync("/music/music.css");
        Assert.Contains("container-type: inline-size;", css);
        Assert.Contains("@container (max-width: 340px)", css);
        Assert.Contains("color: var(--sf-muted);", css);
    }

    [Fact]
    public async Task Ac_FocusPage_ExposesTaskPickerPostSessionPromptAndSafeJs()
    {
        using var client = TestSupport.NewClient(factory);
        var html = await client.GetStringAsync("/tap-trung");

        Assert.Contains("id=\"sf-pomodoro-task\"", html, StringComparison.Ordinal);
        Assert.Contains("Việc đang làm (tùy chọn)", html, StringComparison.Ordinal);
        Assert.Contains("data-sf-task-select", html, StringComparison.Ordinal);
        Assert.Contains("data-sf-task-done-prompt", html, StringComparison.Ordinal);
        Assert.Contains("data-sf-task-done-btn", html, StringComparison.Ordinal);
        Assert.Contains("Đánh dấu đã xong", html, StringComparison.Ordinal);

        var js = await client.GetStringAsync("/focus/pomodoro.js");
        Assert.Contains("/api/tasks/open", js, StringComparison.Ordinal);
        Assert.Contains("/api/tasks/", js, StringComparison.Ordinal);
        Assert.Contains("PATCH", js, StringComparison.Ordinal);
        Assert.DoesNotContain("innerHTML", js, StringComparison.Ordinal);
        Assert.DoesNotContain("outerHTML", js, StringComparison.Ordinal);
        Assert.DoesNotContain("insertAdjacentHTML", js, StringComparison.Ordinal);
    }
}

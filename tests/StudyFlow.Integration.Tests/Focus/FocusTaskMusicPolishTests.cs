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
}

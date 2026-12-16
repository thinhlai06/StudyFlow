namespace StudyFlow.Integration.Tests.Focus;

public sealed class FocusAndTaskRedesignTests(StudyFlowWebFactory factory) : IClassFixture<StudyFlowWebFactory>
{
    [Fact]
    public async Task Ac01_TasksPageRendersPillNavigationProgressAndTaskRowTemplate()
    {
        using var client = TestSupport.NewClient(factory);
        var html = await client.GetStringAsync("/viec");

        Assert.Contains("id=\"task-list-tabs\" class=\"sf-task-list-pills\" role=\"tablist\"", html);
        Assert.Contains("id=\"task-list-progress\"", html);
        Assert.Contains("id=\"task-list-edit\"", html);
        Assert.Contains("id=\"task-list-delete\"", html);
        Assert.Contains("class=\"sf-task-row\"", html);
        Assert.Contains("data-task-accent", html);
        Assert.Contains("data-task-priority", html);
        Assert.DoesNotContain("nav-tabs", html);
    }

    [Fact]
    public async Task Ac02_Ac03_FocusPageRendersAmbientCardCycleDotsTodayProgressAndMusicPanel()
    {
        using var client = TestSupport.NewClient(factory);
        var html = await client.GetStringAsync("/tap-trung");

        Assert.Contains("class=\"sf-segmented sf-pomodoro-modes\"", html);
        Assert.Contains("data-sf-cycle-dots", html);
        Assert.Contains("data-sf-today-progress", html);
        Assert.Contains("Phiên hôm nay", html);
        Assert.Contains("data-music-panel", html);
        Assert.Contains("data-sf-discard-modal", html);
        Assert.Contains("data-sf-setting", html);
    }

    [Fact]
    public async Task Ac01_TasksCss_PreservesWcagContrastForOverdueBadgesInDarkMode()
    {
        using var client = TestSupport.NewClient(factory);
        var css = await client.GetStringAsync("/tasks/tasks.css");

        Assert.DoesNotContain(".sf-task-badge-danger {\r\n  color: #fff;", css);
        Assert.DoesNotContain(".sf-task-badge-danger {\n  color: #fff;", css);
        Assert.Contains(".sf-task-row.is-overdue .sf-task-priority-high", css);
    }
}

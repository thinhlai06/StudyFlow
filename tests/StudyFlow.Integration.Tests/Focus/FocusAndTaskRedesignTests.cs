namespace StudyFlow.Integration.Tests.Focus;

public sealed class FocusAndTaskRedesignTests(StudyFlowWebFactory factory) : IClassFixture<StudyFlowWebFactory>
{
    [Fact]
    public async Task Ac01_TaskListsRenderPillNavigationAndProgress()
    {
        using var client = TestSupport.NewClient(factory);
        var html = await client.GetStringAsync("/viec");

        Assert.Contains("id=\"task-list-tabs\" class=\"sf-task-list-pills\" role=\"tablist\"", html);
        Assert.Contains("id=\"task-list-progress\"", html);
        Assert.Contains("id=\"task-list-edit\"", html);
        Assert.Contains("id=\"task-list-delete\"", html);
        Assert.DoesNotContain("nav-tabs", html);
    }

    [Fact]
    public async Task Ac02_Ac03_FocusRendersSharedModesCycleDotsAndSummaryCards()
    {
        using var client = TestSupport.NewClient(factory);
        var html = await client.GetStringAsync("/tap-trung");

        Assert.Contains("class=\"sf-segmented sf-pomodoro-modes\"", html);
        Assert.Contains("data-sf-cycle-dots", html);
        Assert.Contains("<progress", html);
        Assert.Contains("data-sf-today-progress", html);
        Assert.Contains("Phiên hôm nay", html);
        Assert.Contains("Nhạc nền học bài", html);
        Assert.Contains("data-sf-discard-modal", html);
        Assert.Contains("data-sf-setting", html);
    }
}

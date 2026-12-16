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
}

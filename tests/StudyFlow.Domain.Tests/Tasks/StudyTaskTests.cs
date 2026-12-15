using StudyFlow.Domain.Modules.Tasks;

namespace StudyFlow.Domain.Tests.Tasks;

public sealed class StudyTaskTests
{
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Ac05_RejectsEmptyTitles(string title) =>
        Assert.Throws<ArgumentException>(() => new StudyTask(Guid.NewGuid(), title));

    [Fact]
    public void Ac01_QuickTaskUsesNormalPriorityAndNoDeadline()
    {
        var task = new StudyTask(Guid.NewGuid(), "Ôn Toán");
        Assert.Equal("Normal", task.Priority.ToString());
        Assert.Null(task.DueAt);
    }

    [Theory]
    [InlineData(-1, TaskDeadline.Overdue)]
    [InlineData(0, TaskDeadline.Soon)]
    [InlineData(2879, TaskDeadline.Soon)]
    [InlineData(2880, TaskDeadline.None)]
    public void Ac04_ClassifiesDeadlinesAtTheExactBoundaries(int minutes, TaskDeadline expected)
    {
        var now = new DateTime(2026, 12, 15, 8, 0, 0, DateTimeKind.Utc);
        var task = new StudyTask(Guid.NewGuid(), "Việc cần làm");
        task.Edit(task.ListId, task.Title, null, now.AddMinutes(minutes), TaskPriority.Normal, null, null, 0);

        Assert.Equal(expected, task.DeadlineAt(now));
        task.Toggle(now);
        Assert.Equal(TaskDeadline.None, task.DeadlineAt(now));
    }
}

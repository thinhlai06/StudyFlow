using StudyFlow.Domain.SharedKernel;

namespace StudyFlow.Domain.Modules.Tasks;

public sealed class StudyTask : BaseEntity
{
    private StudyTask()
    {
    }

    public StudyTask(Guid listId, string title)
    {
        ListId = listId;
        Title = title;
    }

    public Guid ListId { get; private set; }

    public string Title { get; private set; } = string.Empty;

    public string? Note { get; private set; }

    public DateTime? DueAt { get; private set; }

    public TaskPriority Priority { get; private set; } = TaskPriority.Medium;

    /// <summary>Thoi luong du kien (phut), 1 den 1440.</summary>
    public short? EstimateMin { get; private set; }

    public Guid? SubjectId { get; private set; }

    public Guid? PlanId { get; private set; }

    /// <summary>Null la chua xong.</summary>
    public DateTime? CompletedAt { get; private set; }

    public int SortOrder { get; private set; }
}

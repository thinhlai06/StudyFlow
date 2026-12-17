using StudyFlow.Domain.SharedKernel;

namespace StudyFlow.Domain.Modules.Tasks;

public sealed class StudyTask : BaseEntity
{
    public const int MaxTitleLength = 200;
    public const int MaxNoteLength = 2000;
    public const int MaxEstimateMin = 1440;

    private StudyTask()
    {
    }

    public StudyTask(Guid listId, string title)
    {
        Edit(listId, title, null, null, TaskPriority.Normal, null, null, 0);
    }

    public Guid ListId { get; private set; }

    public string Title { get; private set; } = string.Empty;

    public string? Note { get; private set; }

    public DateTime? DueAt { get; private set; }

    public TaskPriority Priority { get; private set; } = TaskPriority.Normal;

    /// <summary>Thoi luong du kien (phut), 1 den 1440.</summary>
    public short? EstimateMin { get; private set; }

    public Guid? SubjectId { get; private set; }

    public Guid? PlanId { get; private set; }

    /// <summary>Null la chua xong.</summary>
    public DateTime? CompletedAt { get; private set; }

    public int SortOrder { get; private set; }

    public void Edit(Guid listId, string title, string? note, DateTime? dueAt, TaskPriority priority,
        short? estimateMin, Guid? subjectId, int sortOrder, Guid? planId = null)
    {
        ArgumentNullException.ThrowIfNull(title);
        var trimmed = title.Trim();
        if (trimmed.Length is 0 or > MaxTitleLength || trimmed.Any(char.IsControl))
            throw new ArgumentException("Invalid task title.", nameof(title));
        if (note is { Length: > MaxNoteLength } || note?.Contains('\0') == true)
            throw new ArgumentException("Invalid task note.", nameof(note));
        if (dueAt is { Kind: not DateTimeKind.Utc })
            throw new ArgumentException("The due date must be UTC.", nameof(dueAt));
        if (estimateMin is < 1 or > MaxEstimateMin)
            throw new ArgumentOutOfRangeException(nameof(estimateMin));
        if (!Enum.IsDefined(priority))
            throw new ArgumentOutOfRangeException(nameof(priority));

        ListId = listId;
        Title = trimmed;
        Note = note;
        DueAt = dueAt;
        Priority = priority;
        EstimateMin = estimateMin;
        SubjectId = subjectId;
        PlanId = planId;
        SortOrder = sortOrder;
    }

    public void Toggle(DateTime nowUtc) => CompletedAt = CompletedAt == null ? nowUtc : null;

    public TaskDeadline DeadlineAt(DateTime nowUtc) =>
        CompletedAt != null || DueAt is not { } dueAt ? TaskDeadline.None
        : dueAt < nowUtc ? TaskDeadline.Overdue
        : dueAt - nowUtc < TimeSpan.FromHours(48) ? TaskDeadline.Soon
        : TaskDeadline.None;

    public static IOrderedQueryable<StudyTask> Order(IQueryable<StudyTask> tasks) => tasks
        .OrderBy(task => task.CompletedAt != null)
        .ThenByDescending(task => task.CompletedAt)
        .ThenBy(task => task.CompletedAt == null && task.DueAt == null)
        .ThenBy(task => task.CompletedAt == null ? task.DueAt : null)
        .ThenByDescending(task => task.CompletedAt == null ? task.Priority : TaskPriority.Normal)
        .ThenBy(task => task.Id);
}

public enum TaskDeadline { None, Soon, Overdue }

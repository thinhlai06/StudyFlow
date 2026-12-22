using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Application.Modules.Subjects.Ports;
using StudyFlow.Domain.Modules.Tasks;

namespace StudyFlow.Application.Modules.Tasks;

public sealed record StudyTaskInput(Guid ListId, string? Title, string? Note, DateTime? DueAt,
    string? Priority, int? EstimateMin, Guid? SubjectId, Guid? PlanId, int? SortOrder);

public sealed record StudyTaskDto(Guid Id, Guid ListId, string Title, string? Note, DateTime? DueAt,
    string Priority, short? EstimateMin, Guid? SubjectId, Guid? PlanId, DateTime? CompletedAt, int SortOrder)
{
    public static StudyTaskDto From(StudyTask task) => new(task.Id, task.ListId, task.Title, task.Note, task.DueAt,
        task.Priority.ToString(), task.EstimateMin, task.SubjectId, task.PlanId, task.CompletedAt, task.SortOrder);
}

public sealed record StudyTaskPage(IReadOnlyList<StudyTaskDto> Items, int Page, int PageSize, int TotalItems);

public sealed record OpenTaskOptionDto(Guid Id, string Title, Guid? SubjectId, DateTime? DueAt, string Priority)
{
    public static OpenTaskOptionDto From(StudyTask task) => new(task.Id, task.Title, task.SubjectId, task.DueAt, task.Priority.ToString());
}

public interface IStudyTaskRepository
{
    Task<StudyTaskPage> ListAsync(Guid? listId, bool includeCompleted, int page, int pageSize, CancellationToken ct);
    Task<IReadOnlyList<OpenTaskOptionDto>> ListOpenAsync(Guid? subjectId, int limit, CancellationToken ct);
    Task<StudyTask?> FindAsync(Guid id, CancellationToken ct);
    Task<bool> AddWithinLimitAsync(StudyTask task, int limit, CancellationToken ct);
    Task SaveAsync(CancellationToken ct);
    Task DeleteAsync(StudyTask task, CancellationToken ct);
    Task<IReadOnlyList<StudyTask>> DueBeforeAsync(DateTime exclusiveEndUtc, CancellationToken ct);
}

public sealed class StudyTasks(IStudyTaskRepository tasks, ITaskListRepository lists, ISubjectLookup subjects, IClock clock)
{
    public const int Limit = 1000;

    public Task<StudyTaskPage> ListAsync(Guid? listId, Guid? planId, bool includeCompleted, int page, int pageSize,
        CancellationToken ct)
    {
        if (planId.HasValue) throw new ValidationFailedException("planId", "Chưa hỗ trợ kế hoạch.");
        if (page < 1) throw new ValidationFailedException("page", "Số trang phải từ 1.");
        if (pageSize is < 1 or > 200) throw new ValidationFailedException("pageSize", "Số phần tử phải từ 1 đến 200.");
        return tasks.ListAsync(listId, includeCompleted, page, pageSize, ct);
    }

    public Task<IReadOnlyList<OpenTaskOptionDto>> ListOpenAsync(Guid? subjectId, int limit, CancellationToken ct)
    {
        if (limit is < 1 or > 200) throw new ValidationFailedException("limit", "Số phần tử phải từ 1 đến 200.");
        return tasks.ListOpenAsync(subjectId, limit, ct);
    }

    public async Task<StudyTaskDto> GetAsync(Guid id, CancellationToken ct) => StudyTaskDto.From(await FindAsync(id, ct));

    public async Task<StudyTaskDto> CreateAsync(StudyTaskInput input, CancellationToken ct)
    {
        var priority = await ValidateAsync(input, ct);
        var task = new StudyTask(input.ListId, input.Title!);
        Apply(task, input, priority);
        if (!await tasks.AddWithinLimitAsync(task, Limit, ct))
            throw new LimitExceededException("Đã đạt tối đa 1.000 việc. Hãy xóa bớt việc trước khi thêm.");
        return StudyTaskDto.From(task);
    }

    public async Task<StudyTaskDto> UpdateAsync(Guid id, StudyTaskInput input, CancellationToken ct)
    {
        var task = await FindAsync(id, ct);
        var priority = await ValidateAsync(input, ct);
        Apply(task, input, priority);
        await tasks.SaveAsync(ct);
        return StudyTaskDto.From(task);
    }

    public async Task<StudyTaskDto> ToggleAsync(Guid id, CancellationToken ct)
    {
        var task = await FindAsync(id, ct);
        task.Toggle(clock.UtcNow);
        await tasks.SaveAsync(ct);
        return StudyTaskDto.From(task);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct) => await tasks.DeleteAsync(await FindAsync(id, ct), ct);

    private async Task<StudyTask> FindAsync(Guid id, CancellationToken ct) =>
        await tasks.FindAsync(id, ct) ?? throw new NotFoundException("Không tìm thấy việc cần làm.");

    private static void Apply(StudyTask task, StudyTaskInput input, TaskPriority priority) =>
        task.Edit(input.ListId, input.Title!, input.Note, input.DueAt, priority,
            (short?)input.EstimateMin, input.SubjectId, input.SortOrder ?? task.SortOrder);

    private async Task<TaskPriority> ValidateAsync(StudyTaskInput input, CancellationToken ct)
    {
        var errors = new Dictionary<string, string[]>();
        var title = input.Title?.Trim();
        if (title is null or { Length: 0 or > StudyTask.MaxTitleLength } || title.Any(char.IsControl))
            errors["title"] = ["Nhập tiêu đề hợp lệ từ 1 đến 200 ký tự."];
        if (input.Note is { Length: > StudyTask.MaxNoteLength } || input.Note?.Contains('\0') == true)
            errors["note"] = ["Ghi chú tối đa 2.000 ký tự hợp lệ."];
        if (input.EstimateMin is < 1 or > StudyTask.MaxEstimateMin)
            errors["estimateMin"] = ["Nhập thời lượng từ 1 đến 1.440 phút."];
        if (input.DueAt is { Kind: not DateTimeKind.Utc })
            errors["dueAt"] = ["Hạn hoàn thành phải ở dạng UTC."];
        var priority = TaskPriority.Normal;
        if (input.Priority is { } value && (!Enum.TryParse(value, out priority) || priority.ToString() != value))
            errors["priority"] = ["Chọn độ ưu tiên Thấp, Vừa hoặc Cao."];
        if (input.PlanId.HasValue) errors["planId"] = ["Chưa hỗ trợ kế hoạch."];
        if (input.ListId == Guid.Empty || await lists.FindAsync(input.ListId, ct) is null)
            errors["listId"] = ["Danh sách việc không hợp lệ."];
        if (input.SubjectId is { } subjectId && !await subjects.ExistsAsync(subjectId, ct))
            errors["subjectId"] = ["Môn học không hợp lệ."];
        if (errors.Count != 0) throw new ValidationFailedException(errors);
        return priority;
    }
}

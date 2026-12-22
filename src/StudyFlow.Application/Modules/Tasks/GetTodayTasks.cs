using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Domain.Modules.Tasks;
using StudyFlow.Domain.SharedKernel;

namespace StudyFlow.Application.Modules.Tasks;

public sealed record TodayTaskItem(Guid Id, string Title, DateTime DueAt, bool Overdue);
public sealed record TodayTasksModel(IReadOnlyList<TodayTaskItem> Items, int Total, int Overdue);

public sealed class GetTodayTasks(IStudyTaskRepository tasks, IOwnerSettings settings, IClock clock)
{
    public async Task<TodayTasksModel> HandleAsync(CancellationToken ct)
    {
        var now = clock.UtcNow;
        var owner = await settings.GetAsync(ct);
        var zone = TimeZoneInfo.FindSystemTimeZoneById(owner.TimeZone);
        var day = LearningDay.From(now, zone);
        var tomorrow = new LearningDay(day.Date.AddDays(1)).StartUtc(zone);
        var candidates = await tasks.DueBeforeAsync(tomorrow, ct);
        return new TodayTasksModel(
            candidates.Take(5).Select(task => new TodayTaskItem(task.Id, task.Title, task.DueAt!.Value, task.DeadlineAt(now) == TaskDeadline.Overdue))
                .ToArray(),
            candidates.Count,
            candidates.Count(task => task.DeadlineAt(now) == TaskDeadline.Overdue));
    }
}

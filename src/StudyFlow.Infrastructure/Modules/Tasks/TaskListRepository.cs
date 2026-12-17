using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Application.Modules.Tasks;
using StudyFlow.Application.Modules.Tasks.Ports;
using StudyFlow.Application.Modules.Subjects.Ports;
using StudyFlow.Domain.Modules.Tasks;
using StudyFlow.Infrastructure.Persistence;

namespace StudyFlow.Infrastructure.Modules.Tasks;

public static class TasksModule
{
    public static IServiceCollection AddTasksModule(this IServiceCollection services) =>
        services.AddScoped<ITaskListRepository, TaskListRepository>()
            .AddScoped<IStudyTaskRepository, StudyTaskRepository>()
            .AddScoped<ITaskLookup, StudyTaskRepository>()
            .AddScoped<IPlanTaskPort, StudyTaskRepository>()
            .AddScoped<ISubjectUsageSource, StudyTaskRepository>();
}

internal sealed class TaskListRepository(AppDbContext db) : ITaskListRepository
{
    public async Task<IReadOnlyList<TaskListDto>> ReadAsync(Guid? id, CancellationToken ct)
    {
        var totals = db.Set<StudyTask>().GroupBy(task => task.ListId)
            .Select(group => new
            {
                ListId = group.Key,
                Total = (int?)group.Count(),
                Remaining = (int?)group.Count(task => task.CompletedAt == null),
            });

        return await (from list in db.Set<TaskList>().AsNoTracking()
                      where id == null || list.Id == id
                      join counts in totals on list.Id equals counts.ListId into grouped
                      from counts in grouped.DefaultIfEmpty()
                      orderby list.SortOrder, list.Id
                      select new TaskListDto(list.Id, list.Name, list.ColorHex, list.SortOrder,
                          counts.Remaining ?? 0, counts.Total ?? 0)).ToListAsync(ct);
    }

    public Task<TaskList?> FindAsync(Guid id, CancellationToken ct) =>
        db.Set<TaskList>().SingleOrDefaultAsync(list => list.Id == id, ct);

    public Task<int?> LastSortOrderAsync(CancellationToken ct) =>
        db.Set<TaskList>().MaxAsync(list => (int?)list.SortOrder, ct);

    public async Task AddAsync(TaskList list, bool isDefault, CancellationToken ct)
    {
        db.Add(list);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException error) when (isDefault && error.InnerException is PostgresException
               { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "PK_TaskLists" })
        {
            db.Entry(list).State = EntityState.Detached;
        }
    }

    public async Task SaveAsync(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new NotFoundException("Không tìm thấy danh sách việc.");
        }
    }

    public Task DeleteAsync(TaskList list, CancellationToken ct)
    {
        db.Remove(list);
        return SaveAsync(ct);
    }
}

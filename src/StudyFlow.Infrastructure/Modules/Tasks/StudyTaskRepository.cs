using System.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Application.Modules.Subjects.Ports;
using StudyFlow.Application.Modules.Tasks;
using StudyFlow.Application.Modules.Tasks.Ports;
using StudyFlow.Domain.Modules.Tasks;
using StudyFlow.Infrastructure.Persistence;

namespace StudyFlow.Infrastructure.Modules.Tasks;

internal sealed class StudyTaskRepository(AppDbContext db) : IStudyTaskRepository, ITaskLookup, IPlanTaskPort, ISubjectUsageSource
{
    public SubjectUsageKind Kind => SubjectUsageKind.Tasks;

    public async Task<StudyTaskPage> ListAsync(Guid? listId, bool includeCompleted, int page, int pageSize, CancellationToken ct, Guid? planId = null)
    {
        var query = db.Set<StudyTask>().AsNoTracking().Where(task =>
            (listId == null || task.ListId == listId)
            && (planId == null || task.PlanId == planId)
            && (includeCompleted || task.CompletedAt == null));
        var count = await query.CountAsync(ct);
        var offset = (long)(page - 1) * pageSize;
        var items = offset >= count ? [] : await StudyTask.Order(query).Skip((int)offset).Take(pageSize).ToListAsync(ct);
        return new StudyTaskPage(items.Select(StudyTaskDto.From).ToArray(), page, pageSize, count);
    }

    public Task<StudyTask?> FindAsync(Guid id, CancellationToken ct) =>
        db.Set<StudyTask>().SingleOrDefaultAsync(task => task.Id == id, ct);

    public Task<bool> ExistsAsync(Guid taskId, CancellationToken ct) =>
        db.Set<StudyTask>().AnyAsync(task => task.Id == taskId, ct);

    public async Task<IReadOnlyDictionary<Guid, int>> CountBySubjectAsync(CancellationToken ct) =>
        await db.Set<StudyTask>().Where(task => task.SubjectId != null)
            .GroupBy(task => task.SubjectId!.Value)
            .Select(group => new { SubjectId = group.Key, Count = group.Count() })
            .ToDictionaryAsync(group => group.SubjectId, group => group.Count, ct);

    public async Task<IReadOnlyList<StudyTask>> DueBeforeAsync(DateTime exclusiveEndUtc, CancellationToken ct) =>
        await StudyTask.Order(db.Set<StudyTask>().AsNoTracking().Where(task =>
            task.CompletedAt == null && task.DueAt < exclusiveEndUtc)).ToListAsync(ct);

    public async Task<bool> AddWithinLimitAsync(StudyTask task, int limit, CancellationToken ct)
    {
        // Keep the limit check and insertion in the same serializable transaction.
        for (;;)
        {
            await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
            try
            {
                if (await db.Set<StudyTask>().CountAsync(ct) >= limit) return false;
                db.Add(task);
                await SaveAsync(ct);
                await transaction.CommitAsync(ct);
                return true;
            }
            catch (Exception error) when (error is PostgresException { SqlState: PostgresErrorCodes.SerializationFailure }
                || error.InnerException is PostgresException { SqlState: PostgresErrorCodes.SerializationFailure })
            {
                db.Entry(task).State = EntityState.Detached;
            }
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
            throw new NotFoundException("Không tìm thấy việc cần làm.");
        }
        catch (DbUpdateException error) when (error.InnerException is PostgresException
               { SqlState: PostgresErrorCodes.ForeignKeyViolation, ConstraintName: "FK_StudyTasks_TaskLists_ListId" })
        {
            throw new ValidationFailedException("listId", "Danh sách việc không hợp lệ.");
        }
        catch (DbUpdateException error) when (error.InnerException is PostgresException
               { SqlState: PostgresErrorCodes.ForeignKeyViolation, ConstraintName: "FK_StudyTasks_Subjects_SubjectId" })
        {
            throw new ValidationFailedException("subjectId", "Môn học không hợp lệ.");
        }
        catch (DbUpdateException error) when (error.InnerException is PostgresException
               { SqlState: PostgresErrorCodes.ForeignKeyViolation, ConstraintName: "FK_StudyTasks_Plans_PlanId" })
        {
            throw new ValidationFailedException("planId", "Kế hoạch không hợp lệ.");
        }
    }

    public async Task<IReadOnlyDictionary<Guid, PlanTaskProgress>> GetProgressByPlanIdsAsync(IEnumerable<Guid> planIds, CancellationToken ct)
    {
        var ids = planIds.Distinct().ToArray();
        if (ids.Length == 0)
        {
            return new Dictionary<Guid, PlanTaskProgress>();
        }

        var rows = await db.Set<StudyTask>()
            .AsNoTracking()
            .Where(task => task.PlanId != null && ids.Contains(task.PlanId.Value))
            .GroupBy(task => task.PlanId!.Value)
            .Select(group => new
            {
                PlanId = group.Key,
                Total = group.Count(),
                Done = group.Count(task => task.CompletedAt != null),
            })
            .ToListAsync(ct);

        return rows.ToDictionary(row => row.PlanId, row => new PlanTaskProgress(row.Done, row.Total));
    }

    public async Task DeleteByPlanAsync(Guid planId, CancellationToken ct)
    {
        var items = await db.Set<StudyTask>().Where(task => task.PlanId == planId).ToListAsync(ct);
        if (items.Count > 0)
        {
            db.RemoveRange(items);
            await SaveAsync(ct);
        }
    }

    public Task DeleteAsync(StudyTask task, CancellationToken ct)
    {
        db.Remove(task);
        return SaveAsync(ct);
    }
}

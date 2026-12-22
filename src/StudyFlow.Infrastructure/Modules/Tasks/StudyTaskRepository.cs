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

internal sealed class StudyTaskRepository(AppDbContext db) : IStudyTaskRepository, ITaskLookup, ISubjectUsageSource
{
    public SubjectUsageKind Kind => SubjectUsageKind.Tasks;

    public async Task<StudyTaskPage> ListAsync(Guid? listId, bool includeCompleted, int page, int pageSize, CancellationToken ct)
    {
        var query = db.Set<StudyTask>().AsNoTracking().Where(task =>
            (listId == null || task.ListId == listId) && (includeCompleted || task.CompletedAt == null));
        var count = await query.CountAsync(ct);
        var offset = (long)(page - 1) * pageSize;
        var items = offset >= count ? [] : await StudyTask.Order(query).Skip((int)offset).Take(pageSize).ToListAsync(ct);
        return new StudyTaskPage(items.Select(StudyTaskDto.From).ToArray(), page, pageSize, count);
    }

    public async Task<IReadOnlyList<OpenTaskOptionDto>> ListOpenAsync(Guid? subjectId, int limit, CancellationToken ct)
    {
        var query = db.Set<StudyTask>().AsNoTracking().Where(task =>
            task.CompletedAt == null && (subjectId == null || task.SubjectId == subjectId));
        var rows = await StudyTask.Order(query)
            .Take(limit)
            .Select(task => new { task.Id, task.Title, task.SubjectId, task.DueAt, task.Priority })
            .ToListAsync(ct);
        return rows.Select(row => new OpenTaskOptionDto(row.Id, row.Title, row.SubjectId, row.DueAt, row.Priority.ToString())).ToArray();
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
    }

    public Task DeleteAsync(StudyTask task, CancellationToken ct)
    {
        db.Remove(task);
        return SaveAsync(ct);
    }
}

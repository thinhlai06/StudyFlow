using Microsoft.EntityFrameworkCore;
using Npgsql;
using StudyFlow.Application.Modules.Focus;
using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Domain.Modules.Focus;
using StudyFlow.Infrastructure.Persistence;

namespace StudyFlow.Infrastructure.Modules.Focus;

internal sealed class StudyLogRepository(AppDbContext db) : IStudyLogRepository
{
    public async Task<(StudyLog Entry, bool Created)> AddOnceAsync(StudyLog entry, CancellationToken cancellationToken)
    {
        var logs = db.Set<StudyLog>();
        var existing = await logs.AsNoTracking().SingleOrDefaultAsync(
            log => log.SessionKey == entry.SessionKey, cancellationToken);
        if (existing is not null)
        {
            return (existing, false);
        }

        logs.Add(entry);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            // PostgreSQL stores microseconds. Return the stored value if the input had finer precision.
            if (entry.EndedAtUtc.Ticks % TimeSpan.TicksPerMicrosecond != 0)
            {
                await db.Entry(entry).ReloadAsync(cancellationToken);
            }
            return (entry, true);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: "IX_StudyLogs_OwnerId_SessionKey",
        })
        {
            db.Entry(entry).State = EntityState.Detached;
            var winner = await logs.AsNoTracking().SingleAsync(log => log.SessionKey == entry.SessionKey, cancellationToken);
            return (winner, false);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.ForeignKeyViolation, ConstraintName: "FK_StudyLogs_StudyTasks_TaskId" })
        {
            throw new ValidationFailedException("taskId", "Việc cần làm không hợp lệ.");
        }
    }

    public async Task<IReadOnlyList<StudyLogSample>> ListAsync(
        DateTime startUtc, DateTime? endUtcExclusive, CancellationToken cancellationToken)
    {
        var logs = db.Set<StudyLog>().AsNoTracking().Where(log => log.EndedAtUtc >= startUtc);
        if (endUtcExclusive is { } endUtc)
        {
            logs = logs.Where(log => log.EndedAtUtc < endUtc);
        }

        return await logs.Select(log => new StudyLogSample(log.EndedAtUtc, log.Minutes, log.SubjectId))
            .ToListAsync(cancellationToken);
    }
}

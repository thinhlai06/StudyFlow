using System.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using StudyFlow.Application.Modules.Music;
using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Domain.Modules.Music;
using StudyFlow.Infrastructure.Persistence;

namespace StudyFlow.Infrastructure.Modules.Music;

internal sealed class MusicRepository(AppDbContext db) : IMusicRepository
{
    public async Task<IReadOnlyList<MusicItem>> ListAsync(CancellationToken ct) =>
        await db.Set<MusicItem>().AsNoTracking()
            .OrderBy(item => item.SortOrder).ThenBy(item => item.CreatedAt).ThenBy(item => item.Id).ToListAsync(ct);

    public Task<int> CountAsync(CancellationToken ct) => db.Set<MusicItem>().CountAsync(ct);

    public Task<MusicItem?> FindAsync(Guid id, CancellationToken ct) =>
        db.Set<MusicItem>().SingleOrDefaultAsync(item => item.Id == id, ct);

    public async Task<bool> AppendWithinLimitAsync(MusicItem item, int limit, CancellationToken ct)
    {
        // Serialize the count and append so simultaneous requests cannot exceed the limit.
        const int maxAttempts = 10;
        for (var attempt = 1; ; attempt++)
        {
            await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
            try
            {
                if (await CountAsync(ct) >= limit) return false;
                var last = await db.Set<MusicItem>().MaxAsync(other => (int?)other.SortOrder, ct);
                item.PlaceAt((last ?? -1) + 1);
                db.Add(item);
                await SaveAsync(ct);
                await transaction.CommitAsync(ct);
                return true;
            }
            catch (Exception error) when (attempt < maxAttempts && IsRetryableConcurrencyFailure(error))
            {
                db.Entry(item).State = EntityState.Detached;
                try
                {
                    await transaction.RollbackAsync(ct);
                }
                catch (InvalidOperationException)
                {
                    // Transaction already completed/aborted by PostgreSQL.
                }
                catch (NpgsqlException)
                {
                    // Transaction already aborted by PostgreSQL.
                }

                await Task.Delay(attempt * 20, ct);
            }
        }
    }

    private static bool IsRetryableConcurrencyFailure(Exception error)
    {
        for (var current = error; current is not null; current = current.InnerException)
        {
            if (current is PostgresException
                {
                    SqlState: PostgresErrorCodes.SerializationFailure or PostgresErrorCodes.DeadlockDetected
                })
            {
                return true;
            }

            if (current is AggregateException aggregate
                && aggregate.InnerExceptions.Any(IsRetryableConcurrencyFailure))
            {
                return true;
            }
        }

        return false;
    }

    public async Task SaveAsync(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new NotFoundException("Không tìm thấy mục nhạc.");
        }
    }

    public Task DeleteAsync(MusicItem item, CancellationToken ct)
    {
        db.Remove(item);
        return SaveAsync(ct);
    }
}

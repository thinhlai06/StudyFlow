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
        for (;;)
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
            catch (Exception error) when (error is PostgresException { SqlState: PostgresErrorCodes.SerializationFailure }
                || error.InnerException is PostgresException { SqlState: PostgresErrorCodes.SerializationFailure })
            {
                db.Entry(item).State = EntityState.Detached;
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
            throw new NotFoundException("Không tìm thấy mục nhạc.");
        }
    }

    public Task DeleteAsync(MusicItem item, CancellationToken ct)
    {
        db.Remove(item);
        return SaveAsync(ct);
    }
}

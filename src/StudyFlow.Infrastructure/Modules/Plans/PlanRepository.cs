using Microsoft.EntityFrameworkCore;
using Npgsql;
using StudyFlow.Application.Modules.Plans.Ports;
using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Domain.Modules.Plans;
using StudyFlow.Infrastructure.Persistence;

namespace StudyFlow.Infrastructure.Modules.Plans;

internal sealed class PlanRepository(AppDbContext db) : IPlanRepository, IPlanLookup
{
    public async Task<IReadOnlyList<Plan>> ListAsync(CancellationToken ct) =>
        await db.Set<Plan>()
            .AsNoTracking()
            .OrderBy(p => p.EndDate)
            .ThenBy(p => p.StartDate)
            .ThenBy(p => p.Id)
            .ToListAsync(ct);

    public Task<Plan?> FindAsync(Guid id, CancellationToken ct) =>
        db.Set<Plan>().SingleOrDefaultAsync(p => p.Id == id, ct);

    public Task<bool> ExistsAsync(Guid id, CancellationToken ct) =>
        db.Set<Plan>().AnyAsync(p => p.Id == id, ct);

    public Task AddAsync(Plan plan, CancellationToken ct)
    {
        db.Set<Plan>().Add(plan);
        return SaveAsync(ct);
    }

    public Task UpdateAsync(Plan plan, CancellationToken ct)
    {
        db.Set<Plan>().Update(plan);
        return SaveAsync(ct);
    }

    public Task DeleteAsync(Plan plan, CancellationToken ct)
    {
        db.Set<Plan>().Remove(plan);
        return SaveAsync(ct);
    }

    private async Task SaveAsync(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new NotFoundException("Không tìm thấy kế hoạch.");
        }
        catch (DbUpdateException error) when (error.InnerException is PostgresException
               { SqlState: PostgresErrorCodes.ForeignKeyViolation, ConstraintName: "FK_Plans_Subjects_SubjectId" })
        {
            throw new ValidationFailedException("subjectId", "Môn học không hợp lệ.");
        }
    }
}

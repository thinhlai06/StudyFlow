using StudyFlow.Domain.Modules.Plans;

namespace StudyFlow.Application.Modules.Plans.Ports;

public interface IPlanRepository
{
    Task<IReadOnlyList<Plan>> ListAsync(CancellationToken ct);

    Task<Plan?> FindAsync(Guid id, CancellationToken ct);

    Task<bool> ExistsAsync(Guid id, CancellationToken ct);

    Task AddAsync(Plan plan, CancellationToken ct);

    Task UpdateAsync(Plan plan, CancellationToken ct);

    Task DeleteAsync(Plan plan, CancellationToken ct);
}

namespace StudyFlow.Application.Modules.Tasks.Ports;

public sealed record PlanTaskProgress(int Done, int Total);

/// <summary>Port cong khai cua module Tasks de module Plans doc tien do viec va xoa viec khi xoa ke hoach (US-13).</summary>
public interface IPlanTaskPort
{
    Task<IReadOnlyDictionary<Guid, PlanTaskProgress>> GetProgressByPlanIdsAsync(IEnumerable<Guid> planIds, CancellationToken ct);

    Task DeleteByPlanAsync(Guid planId, CancellationToken ct);
}

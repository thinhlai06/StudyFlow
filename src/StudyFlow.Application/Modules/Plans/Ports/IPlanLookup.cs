namespace StudyFlow.Application.Modules.Plans.Ports;

/// <summary>Port cong khai cua module Plans de module khac (nhu Tasks) kiem planId thuoc khong gian hien tai (R1).</summary>
public interface IPlanLookup
{
    Task<bool> ExistsAsync(Guid planId, CancellationToken ct);
}

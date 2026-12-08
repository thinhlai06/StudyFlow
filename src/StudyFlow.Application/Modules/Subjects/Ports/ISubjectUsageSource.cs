namespace StudyFlow.Application.Modules.Subjects.Ports;

/// <summary>Module khac hien thuc de Subjects hien so lieu ma khong doc bang cua ho. Moi nguon tra toan bo mon co du lieu.</summary>
public interface ISubjectUsageSource
{
    SubjectUsageKind Kind { get; }

    Task<IReadOnlyDictionary<Guid, int>> CountBySubjectAsync(CancellationToken ct);
}

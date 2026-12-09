namespace StudyFlow.Application.Modules.Focus.Ports;

public sealed record RecordStudyLogRequest(
    StudyLogKind Kind,
    int Minutes,
    DateTime EndedAtUtc,
    string SessionKey,
    Guid? SubjectId = null,
    Guid? TaskId = null);

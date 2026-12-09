namespace StudyFlow.Application.Modules.Focus.Ports;

public sealed record StudyLogEntry(
    Guid Id,
    StudyLogKind Kind,
    int Minutes,
    Guid? SubjectId,
    Guid? TaskId,
    DateTime EndedAtUtc,
    string SessionKey);

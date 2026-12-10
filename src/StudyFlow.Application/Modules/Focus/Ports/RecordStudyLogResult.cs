namespace StudyFlow.Application.Modules.Focus.Ports;

/// <summary>When Created is false, Entry is the existing record for the session key.</summary>
public sealed record RecordStudyLogResult(StudyLogEntry Entry, bool Created);

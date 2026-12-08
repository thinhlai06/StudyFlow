namespace StudyFlow.Application.Modules.Subjects;

/// <summary>Du lieu tao hoac sua mon (docs/api/schemas/subjects.yaml, SubjectInput). Khong co OwnerId (R1).</summary>
public sealed record SubjectInput(string? Name, string? ColorHex);

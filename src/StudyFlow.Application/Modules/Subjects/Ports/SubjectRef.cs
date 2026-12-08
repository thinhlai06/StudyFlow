namespace StudyFlow.Application.Modules.Subjects.Ports;

/// <summary>Thong tin toi thieu cua mot mon cho module khac hien thi (ten, mau).</summary>
public sealed record SubjectRef(Guid Id, string Name, string ColorHex);

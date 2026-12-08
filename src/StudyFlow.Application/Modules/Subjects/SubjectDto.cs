using StudyFlow.Domain.Modules.Subjects;

namespace StudyFlow.Application.Modules.Subjects;

public sealed record SubjectDto(Guid Id, string Name, string ColorHex, int TaskCount, int CardCount, int StudyMinutes)
{
    internal static SubjectDto From(Subject subject, SubjectUsage usage) =>
        new(subject.Id, subject.Name, subject.ColorHex, usage.Tasks(subject.Id), usage.Cards(subject.Id), usage.StudyMinutes(subject.Id));
}

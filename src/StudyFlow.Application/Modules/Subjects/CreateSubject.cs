using StudyFlow.Domain.Modules.Subjects;

namespace StudyFlow.Application.Modules.Subjects;

/// <summary>
/// Tao mon (AC 2, 3, 4, 6): chuan hoa va kiem tra dau vao, chan trung ten khong phan biet hoa thuong, roi luu.
/// Hai request cung luc co the cung qua buoc kiem trung; chi muc UNIQUE o DB chan nguoi den sau (repository dich thanh ConflictException).
/// </summary>
public sealed class CreateSubject(ISubjectRepository subjects)
{
    public async Task<SubjectDto> HandleAsync(SubjectInput input, CancellationToken cancellationToken)
    {
        var (name, color) = SubjectRules.Validate(input);
        SubjectRules.EnsureNameIsFree(await subjects.ListAsync(cancellationToken), name, exceptId: null);

        var subject = new Subject(name, color);
        await subjects.AddAsync(subject, cancellationToken);

        // Mon moi chua co viec, the hay gio hoc nao gan vao.
        return new SubjectDto(subject.Id, subject.Name, subject.ColorHex, 0, 0, 0);
    }
}

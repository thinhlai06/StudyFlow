using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Application.Modules.Subjects;
using StudyFlow.Application.Modules.Subjects.Ports;

namespace StudyFlow.Application.Tests.Subjects;

/// <summary>US-04 AC 3, 5: sua ten, mau; doi sang ten mon khac bi chan; giu nguyen ten cua chinh no thi khong.</summary>
public sealed class UpdateSubjectTests
{
    private readonly FakeSubjectRepository repository = new();

    private UpdateSubject Update(params ISubjectUsageSource[] sources) => new(repository, sources);

    [Fact]
    public async Task RenameAndRecolor_UpdatesTheSubject()
    {
        var subject = repository.Seed("Toán", "#2563EB");

        var dto = await Update().HandleAsync(subject.Id, new SubjectInput(" Đại  số ", "#7c3aed"), CancellationToken.None);

        Assert.Equal("Đại số", dto.Name);
        Assert.Equal("#7C3AED", dto.ColorHex);
        Assert.Equal("Đại số", subject.Name);
        Assert.Equal("#7C3AED", subject.ColorHex);
        Assert.Equal(1, repository.WriteCount);
    }

    [Fact]
    public async Task KeepingItsOwnName_IsNotAConflict()
    {
        var subject = repository.Seed("Toán", "#2563EB");

        var dto = await Update().HandleAsync(subject.Id, new SubjectInput("Toán", "#DB2777"), CancellationToken.None);

        Assert.Equal("#DB2777", dto.ColorHex);
    }

    [Fact]
    public async Task ChangingOnlyTheCaseOfItsOwnName_IsNotAConflict()
    {
        var subject = repository.Seed("Toán");

        var dto = await Update().HandleAsync(subject.Id, new SubjectInput("TOÁN", "#2563EB"), CancellationToken.None);

        Assert.Equal("TOÁN", dto.Name);
    }

    [Fact]
    public async Task RenamingToAnotherSubjectsName_IsAConflict()
    {
        var toan = repository.Seed("Toán");
        repository.Seed("Văn");

        var ex = await Assert.ThrowsAsync<ConflictException>(() =>
            Update().HandleAsync(toan.Id, new SubjectInput(" văn ", "#2563EB"), CancellationToken.None));

        Assert.Equal("Môn này đã có.", ex.Message);
        Assert.Equal("Toán", toan.Name);
        Assert.Equal(0, repository.WriteCount);
    }

    [Fact]
    public async Task UnknownId_IsNotFound() =>
        await Assert.ThrowsAsync<NotFoundException>(() =>
            Update().HandleAsync(Guid.NewGuid(), new SubjectInput("Toán", "#2563EB"), CancellationToken.None));

    [Fact]
    public async Task InvalidInput_FailsValidationAndChangesNothing()
    {
        var subject = repository.Seed("Toán", "#2563EB");

        var ex = await Assert.ThrowsAsync<ValidationFailedException>(() =>
            Update().HandleAsync(subject.Id, new SubjectInput("", "#000000"), CancellationToken.None));

        Assert.Equal(["colorHex", "name"], ex.Errors.Keys.Order());
        Assert.Equal("Toán", subject.Name);
        Assert.Equal("#2563EB", subject.ColorHex);
    }

    [Fact]
    public async Task Result_CarriesTheUsageNumbers()
    {
        var subject = repository.Seed("Toán");

        var dto = await Update(
            new FakeUsageSource(SubjectUsageKind.Cards, (subject.Id, 7)),
            new FakeUsageSource(SubjectUsageKind.StudyMinutes, (subject.Id, 85)))
            .HandleAsync(subject.Id, new SubjectInput("Toán", "#2563EB"), CancellationToken.None);

        Assert.Equal(0, dto.TaskCount);
        Assert.Equal(7, dto.CardCount);
        Assert.Equal(85, dto.StudyMinutes);
    }
}

using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Application.Modules.Subjects;

namespace StudyFlow.Application.Tests.Subjects;

/// <summary>US-04 AC 8, 9: xoa mon; mon khong co (hoac cua khong gian khac) la NotFound.</summary>
public sealed class DeleteSubjectTests
{
    private readonly FakeSubjectRepository repository = new();

    [Fact]
    public async Task ExistingSubject_IsDeleted()
    {
        var subject = repository.Seed("Toán");
        repository.Seed("Văn");

        await new DeleteSubject(repository).HandleAsync(subject.Id, CancellationToken.None);

        Assert.DoesNotContain(repository.All, s => s.Id == subject.Id);
        Assert.Single(repository.All);
    }

    [Fact]
    public async Task UnknownId_IsNotFound()
    {
        repository.Seed("Toán");

        await Assert.ThrowsAsync<NotFoundException>(() =>
            new DeleteSubject(repository).HandleAsync(Guid.NewGuid(), CancellationToken.None));

        Assert.Single(repository.All);
    }
}

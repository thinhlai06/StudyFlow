using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Application.Modules.Subjects;
using StudyFlow.Application.Modules.Subjects.Ports;

namespace StudyFlow.Application.Tests.Subjects;

/// <summary>US-04 AC 10 va thu tu danh sach: theo ten, khong phan biet hoa thuong, van hoa vi-VN; so lieu tu ISubjectUsageSource.</summary>
public sealed class ListSubjectsTests
{
    private readonly FakeSubjectRepository repository = new();

    [Fact]
    public async Task EmptySpace_ReturnsAnEmptyList()
    {
        var list = await new ListSubjects(repository, []).HandleAsync(CancellationToken.None);

        Assert.Empty(list);
    }

    [Fact]
    public async Task Subjects_AreSortedByNameInVietnameseOrder()
    {
        repository.Seed("Toán");
        repository.Seed("Hóa");
        repository.Seed("Địa lý");
        repository.Seed("Anh");

        var list = await new ListSubjects(repository, []).HandleAsync(CancellationToken.None);

        Assert.Equal(["Anh", "Địa lý", "Hóa", "Toán"], list.Select(s => s.Name));
    }

    [Fact]
    public async Task Sorting_IgnoresCase()
    {
        repository.Seed("văn");
        repository.Seed("Toán");
        repository.Seed("anh");
        repository.Seed("Sử");

        var list = await new ListSubjects(repository, []).HandleAsync(CancellationToken.None);

        Assert.Equal(["anh", "Sử", "Toán", "văn"], list.Select(s => s.Name));
    }

    [Fact]
    public async Task WithoutAnyUsageSource_AllNumbersAreZero()
    {
        repository.Seed("Toán");

        var list = await new ListSubjects(repository, []).HandleAsync(CancellationToken.None);

        var dto = Assert.Single(list);
        Assert.Equal((0, 0, 0), (dto.TaskCount, dto.CardCount, dto.StudyMinutes));
    }

    [Fact]
    public async Task NumbersAreMergedFromEverySource_AndMissingSubjectsAreZero()
    {
        var toan = repository.Seed("Toán");
        var van = repository.Seed("Văn");
        var sources = new ISubjectUsageSource[]
        {
            new FakeUsageSource(SubjectUsageKind.Tasks, (toan.Id, 12)),
            new FakeUsageSource(SubjectUsageKind.Cards, (toan.Id, 3), (van.Id, 40)),
            new FakeUsageSource(SubjectUsageKind.StudyMinutes, (van.Id, 85)),
        };

        var list = await new ListSubjects(repository, sources).HandleAsync(CancellationToken.None);

        var toanDto = list.Single(s => s.Id == toan.Id);
        var vanDto = list.Single(s => s.Id == van.Id);
        Assert.Equal((12, 3, 0), (toanDto.TaskCount, toanDto.CardCount, toanDto.StudyMinutes));
        Assert.Equal((0, 40, 85), (vanDto.TaskCount, vanDto.CardCount, vanDto.StudyMinutes));
    }

    [Fact]
    public async Task UsageOfASubjectThatNoLongerExists_IsIgnored()
    {
        var toan = repository.Seed("Toán");
        var sources = new ISubjectUsageSource[]
        {
            new FakeUsageSource(SubjectUsageKind.Cards, (toan.Id, 3), (Guid.NewGuid(), 99)),
        };

        var list = await new ListSubjects(repository, sources).HandleAsync(CancellationToken.None);

        Assert.Equal(3, Assert.Single(list).CardCount);
    }

    [Fact]
    public async Task GetSubject_ReturnsOneSubjectWithItsNumbers()
    {
        var toan = repository.Seed("Toán", "#DB2777");

        var dto = await new GetSubject(repository, [new FakeUsageSource(SubjectUsageKind.Tasks, (toan.Id, 5))])
            .HandleAsync(toan.Id, CancellationToken.None);

        Assert.Equal("Toán", dto.Name);
        Assert.Equal("#DB2777", dto.ColorHex);
        Assert.Equal(5, dto.TaskCount);
    }

    [Fact]
    public async Task GetSubject_UnknownId_IsNotFound() =>
        await Assert.ThrowsAsync<NotFoundException>(() =>
            new GetSubject(repository, []).HandleAsync(Guid.NewGuid(), CancellationToken.None));
}

using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Application.Modules.Subjects;

namespace StudyFlow.Application.Tests.Subjects;

/// <summary>US-04 AC 2, 3, 4: tao mon, chuan hoa, chan trung ten khong phan biet hoa thuong.</summary>
public sealed class CreateSubjectTests
{
    private readonly FakeSubjectRepository repository = new();

    private CreateSubject Create() => new(repository);

    [Fact]
    public async Task ValidInput_CreatesTheSubjectWithZeroUsage()
    {
        var dto = await Create().HandleAsync(new SubjectInput("  Vật   lý ", "#db2777"), CancellationToken.None);

        Assert.Equal("Vật lý", dto.Name);
        Assert.Equal("#DB2777", dto.ColorHex);
        Assert.Equal(0, dto.TaskCount);
        Assert.Equal(0, dto.CardCount);
        Assert.Equal(0, dto.StudyMinutes);
        Assert.NotEqual(Guid.Empty, dto.Id);
        var saved = Assert.Single(repository.All);
        Assert.Equal(dto.Id, saved.Id);
        Assert.Equal("Vật lý", saved.Name);
    }

    [Theory]
    [InlineData("toán")]
    [InlineData(" Toán ")]
    [InlineData("TOÁN")]
    [InlineData("Toa\u0301n")]
    public async Task SameNameIgnoringCaseSpacingOrUnicodeForm_IsAConflict(string name)
    {
        repository.Seed("Toán");

        var ex = await Assert.ThrowsAsync<ConflictException>(() =>
            Create().HandleAsync(new SubjectInput(name, "#059669"), CancellationToken.None));

        Assert.Equal("Môn này đã có.", ex.Message);
        Assert.Single(repository.All);
        Assert.Equal(0, repository.WriteCount);
    }

    [Fact]
    public async Task NameWithoutDiacritics_IsADifferentSubject()
    {
        repository.Seed("Toán");

        var dto = await Create().HandleAsync(new SubjectInput("Toan", "#059669"), CancellationToken.None);

        Assert.Equal("Toan", dto.Name);
        Assert.Equal(2, repository.All.Count);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("    ")]
    public async Task BlankName_FailsOnTheNameField(string? name)
    {
        var ex = await Assert.ThrowsAsync<ValidationFailedException>(() =>
            Create().HandleAsync(new SubjectInput(name, "#2563EB"), CancellationToken.None));

        Assert.Equal(["name"], ex.Errors.Keys);
        Assert.Empty(repository.All);
    }

    [Fact]
    public async Task NameOf101Characters_FailsOnTheNameField()
    {
        var ex = await Assert.ThrowsAsync<ValidationFailedException>(() =>
            Create().HandleAsync(new SubjectInput(new string('a', 101), "#2563EB"), CancellationToken.None));

        Assert.Equal(["name"], ex.Errors.Keys);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("#000000")]
    public async Task ColorOutsideThePalette_FailsOnTheColorField(string? color)
    {
        var ex = await Assert.ThrowsAsync<ValidationFailedException>(() =>
            Create().HandleAsync(new SubjectInput("Toán", color), CancellationToken.None));

        Assert.Equal(["colorHex"], ex.Errors.Keys);
        Assert.Empty(repository.All);
    }

    [Fact]
    public async Task BadNameAndBadColor_ReportBothFields()
    {
        var ex = await Assert.ThrowsAsync<ValidationFailedException>(() =>
            Create().HandleAsync(new SubjectInput("", "nope"), CancellationToken.None));

        Assert.Equal(["colorHex", "name"], ex.Errors.Keys.Order());
    }

    [Fact]
    public async Task ExactDuplicateCaughtByTheDatabaseIndex_StillBecomesConflict()
    {
        // Hai request cung luc deu thay "chua co" roi moi ghi: lop kiem tra o Application bi qua mat, chi muc o DB chan.
        var racing = new RacingRepository(repository);
        racing.Seed("Toán");

        await Assert.ThrowsAsync<ConflictException>(() =>
            new CreateSubject(racing).HandleAsync(new SubjectInput("Toán", "#2563EB"), CancellationToken.None));
    }

    /// <summary>Luon bao "chua co mon nao" khi liet ke, nhung van ghi vao kho that (co chi muc UNIQUE).</summary>
    private sealed class RacingRepository(FakeSubjectRepository inner) : ISubjectRepository
    {
        public void Seed(string name) => inner.Seed(name);

        public Task<IReadOnlyList<StudyFlow.Domain.Modules.Subjects.Subject>> ListAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<StudyFlow.Domain.Modules.Subjects.Subject>>([]);

        public Task<StudyFlow.Domain.Modules.Subjects.Subject?> FindAsync(Guid id, CancellationToken cancellationToken) =>
            inner.FindAsync(id, cancellationToken);

        public Task AddAsync(StudyFlow.Domain.Modules.Subjects.Subject subject, CancellationToken cancellationToken) =>
            inner.AddAsync(subject, cancellationToken);

        public Task UpdateAsync(StudyFlow.Domain.Modules.Subjects.Subject subject, CancellationToken cancellationToken) =>
            inner.UpdateAsync(subject, cancellationToken);

        public Task DeleteAsync(StudyFlow.Domain.Modules.Subjects.Subject subject, CancellationToken cancellationToken) =>
            inner.DeleteAsync(subject, cancellationToken);
    }
}
